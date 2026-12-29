using System.Diagnostics;
using Pulsebar.Core.Measurements;
using Pulsebar.Events;

namespace Pulsebar.Bar;

internal sealed class MeasurementLoop(
    MeasurementSources sources,
    Action<IReadOnlyList<ComponentMeasurement>> publish,
    EventReporter events,
    TimeSpan interval) : IMeasuring
{
    private static readonly TimeSpan WarmUp = TimeSpan.FromMilliseconds(500);

    private readonly Lock _lock = new();
    private TaskCompletionSource? _paused;

    public static TimeSpan DefaultInterval { get; } = TimeSpan.FromSeconds(2);

    public void Pause()
    {
        lock (_lock)
        {
            _paused ??= new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        }
    }

    public void Resume()
    {
        lock (_lock)
        {
            _paused?.SetResult();
            _paused = null;
        }
    }

    public async Task RunAsync(CancellationToken stopping)
    {
        try
        {
            while (true)
            {
                await WaitWhilePausedAsync(stopping).ConfigureAwait(false);
                var startedAt = Stopwatch.GetTimestamp();
                ReadAnd(publish);
                await Task.Delay(GetRemainingInterval(startedAt), stopping).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (stopping.IsCancellationRequested)
        {
            return;
        }
    }

    private TimeSpan GetRemainingInterval(long startedAt)
    {
        var remaining = interval - Stopwatch.GetElapsedTime(startedAt);
        var minimum = interval / 4;

        return remaining > minimum ? remaining : minimum;
    }

    private async Task WaitWhilePausedAsync(CancellationToken stopping)
    {
        while (GetResumption() is { } resumption)
        {
            await resumption.WaitAsync(stopping).ConfigureAwait(false);
            ReadAnd(DiscardAverageOfThePause);
            await Task.Delay(WarmUp, stopping).ConfigureAwait(false);
        }
    }

    private Task? GetResumption()
    {
        lock (_lock)
        {
            return _paused?.Task;
        }
    }

    private static void DiscardAverageOfThePause(IReadOnlyList<ComponentMeasurement> measurements)
    {
    }

    private void ReadAnd(Action<IReadOnlyList<ComponentMeasurement>> handle)
    {
        try
        {
            var measurements = sources.Read();

            if (measurements.Count > 0)
            {
                handle(measurements);
            }
        }
        catch (Exception exception)
        {
            events.ReportBarFailure(exception);
        }
    }
}
