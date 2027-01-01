using System.IO;
using System.Net.Http;
using System.Net.Sockets;
using Pulsebar.Events;
using Pulsebar.Updates;

namespace Pulsebar.Bar;

internal sealed class UpdateSearch(
    IReleaseSource releases,
    IInstallerStore installers,
    Version installed,
    EventReporter events,
    TimeProvider clock,
    Func<TimeSpan, CancellationToken, Task> wait,
    Action<Installer?> offer) : IDisposable
{
    public static readonly TimeSpan Interval = TimeSpan.FromDays(1);
    public static readonly TimeSpan RetryInterval = TimeSpan.FromHours(1);

    private static readonly TimeSpan CheckInterval = TimeSpan.FromMinutes(15);

    private CancellationTokenSource? _stopping;
    private bool? _isEnabled;
    private Installer? _offered;

    public Task Work { get; private set; } = Task.CompletedTask;

    public void SetEnabled(bool isEnabled)
    {
        if (isEnabled == _isEnabled)
        {
            return;
        }

        _isEnabled = isEnabled;
        Dispose();
        var previous = Work;

        if (isEnabled)
        {
            _stopping = new CancellationTokenSource();
            var stopping = _stopping.Token;
            Work = Task.Run(() => RunAfterAsync(previous, stopping), CancellationToken.None);
        }
        else
        {
            Work = Task.Run(() => ClearAfterAsync(previous), CancellationToken.None);
        }
    }

    public void Dispose()
    {
        _stopping?.Cancel();
        _stopping?.Dispose();
        _stopping = null;
    }

    private async Task ClearAfterAsync(Task previous)
    {
        await previous.ConfigureAwait(false);

        try
        {
            Clear();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            events.ReportFailedUpdateDownload(exception);
        }
    }

    private async Task RunAfterAsync(Task previous, CancellationToken stopping)
    {
        await previous.ConfigureAwait(false);

        try
        {
            var next = clock.GetUtcNow();

            while (true)
            {
                stopping.ThrowIfCancellationRequested();

                if (IsDue(next))
                {
                    var interval = await SearchAsync(stopping).ConfigureAwait(false);
                    next = clock.GetUtcNow() + interval;
                }

                // Windows timers do not count the time the computer is asleep, so the date is checked often.
                await wait(CheckInterval, stopping).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (stopping.IsCancellationRequested)
        {
            return;
        }
    }

    private bool IsDue(DateTimeOffset next)
    {
        var remaining = next - clock.GetUtcNow();

        return remaining <= TimeSpan.Zero || remaining > Interval;
    }

    private async Task<TimeSpan> SearchAsync(CancellationToken stopping)
    {
        Release latest;

        try
        {
            latest = await releases.ReadLatestAsync(stopping).ConfigureAwait(false);
        }
        catch (Exception exception) when (!stopping.IsCancellationRequested)
        {
            ReportUnlessOffline(exception, events.ReportFailedUpdateSearch);

            return RetryInterval;
        }

        try
        {
            await PrepareAsync(latest, stopping).ConfigureAwait(false);

            return Interval;
        }
        catch (Exception exception) when (!stopping.IsCancellationRequested)
        {
            ReportUnlessOffline(exception, events.ReportFailedUpdateDownload);

            return exception is InvalidDataException ? Interval : RetryInterval;
        }
    }

    private async Task PrepareAsync(Release latest, CancellationToken stopping)
    {
        if (latest.Version <= installed)
        {
            Clear();
        }
        else if (latest != _offered?.Release)
        {
            Offer(null);
            var installer = await installers.PrepareAsync(latest, stopping).ConfigureAwait(false);
            stopping.ThrowIfCancellationRequested();
            Offer(installer);
        }
    }

    private void Clear()
    {
        Offer(null);
        installers.Clear();
    }

    private void Offer(Installer? installer)
    {
        if (installer != _offered)
        {
            _offered = installer;
            offer(installer);
        }
    }

    private static void ReportUnlessOffline(Exception exception, Action<Exception> report)
    {
        if (!IsWithoutConnection(exception))
        {
            report(exception);
        }
    }

    private static bool IsWithoutConnection(Exception exception)
    {
        return exception switch
        {
            OperationCanceledException => true,
            HttpRequestException failure => IsWithoutConnection(failure.HttpRequestError),
            HttpIOException failure => IsWithoutConnection(failure.HttpRequestError),
            IOException { InnerException: SocketException } => true,
            _ => false,
        };
    }

    private static bool IsWithoutConnection(HttpRequestError error)
    {
        return error is HttpRequestError.NameResolutionError
            or HttpRequestError.ConnectionError
            or HttpRequestError.ResponseEnded;
    }
}
