using System.Net.Http;
using Pulsebar.Events;
using Pulsebar.Updates;

namespace Pulsebar.Bar;

internal sealed class UpdateSearch(
    IReleaseSource source,
    Version installed,
    EventReporter events,
    TimeProvider clock,
    Func<TimeSpan, CancellationToken, Task> wait,
    Action<Release> found) : IDisposable
{
    public static readonly TimeSpan Interval = TimeSpan.FromDays(1);
    public static readonly TimeSpan RetryInterval = TimeSpan.FromHours(1);

    private static readonly TimeSpan CheckInterval = TimeSpan.FromMinutes(15);

    private CancellationTokenSource? _stopping;

    public Task Work { get; private set; } = Task.CompletedTask;

    public void SetEnabled(bool isEnabled)
    {
        if (!isEnabled)
        {
            Dispose();
        }
        else if (_stopping is null)
        {
            _stopping = new CancellationTokenSource();
            var stopping = _stopping.Token;
            Work = Task.Run(() => RunAsync(stopping), CancellationToken.None);
        }
    }

    public void Dispose()
    {
        _stopping?.Cancel();
        _stopping?.Dispose();
        _stopping = null;
    }

    private async Task RunAsync(CancellationToken stopping)
    {
        try
        {
            var next = clock.GetUtcNow();

            while (true)
            {
                if (IsDue(next))
                {
                    var hasAnswered = await TrySearchAsync(stopping).ConfigureAwait(false);
                    next = clock.GetUtcNow() + (hasAnswered ? Interval : RetryInterval);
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

    private async Task<bool> TrySearchAsync(CancellationToken stopping)
    {
        try
        {
            var latest = await source.ReadLatestAsync(stopping).ConfigureAwait(false);
            stopping.ThrowIfCancellationRequested();

            if (latest.Version > installed)
            {
                found(latest);
            }

            return true;
        }
        catch (Exception exception) when (!stopping.IsCancellationRequested)
        {
            if (!IsWithoutConnection(exception))
            {
                events.ReportFailedUpdateSearch(exception);
            }

            return false;
        }
    }

    private static bool IsWithoutConnection(Exception exception)
    {
        return exception is OperationCanceledException or HttpRequestException
        {
            HttpRequestError: HttpRequestError.NameResolutionError
                or HttpRequestError.ConnectionError
                or HttpRequestError.ResponseEnded,
        };
    }
}
