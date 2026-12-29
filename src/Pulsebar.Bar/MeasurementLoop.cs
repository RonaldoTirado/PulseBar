using Pulsebar.Core.Measurements;
using Pulsebar.Events;

namespace Pulsebar.Bar;

internal sealed class MeasurementLoop(
    MeasurementSources sources,
    Action<IReadOnlyList<ComponentMeasurement>> publish,
    EventReporter events,
    TimeSpan interval)
{
    public static TimeSpan DefaultInterval { get; } = TimeSpan.FromSeconds(2);

    public async Task RunAsync(CancellationToken stopping)
    {
        using var timer = new PeriodicTimer(interval);

        try
        {
            do
            {
                PublishOnce();
            }
            while (await timer.WaitForNextTickAsync(stopping).ConfigureAwait(false));
        }
        catch (OperationCanceledException) when (stopping.IsCancellationRequested)
        {
            return;
        }
    }

    private void PublishOnce()
    {
        try
        {
            var measurements = sources.Read();

            if (measurements.Count > 0)
            {
                publish(measurements);
            }
        }
        catch (Exception exception)
        {
            events.ReportBarFailure(exception);
        }
    }
}
