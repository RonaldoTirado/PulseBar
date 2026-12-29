using Pulsebar.Channel;
using Pulsebar.Core.Measurements;
using Pulsebar.Events;
using Pulsebar.Sensors;
using Pulsebar.Sensors.Disks;

namespace Pulsebar.Bar;

internal sealed class MeasurementSources : IMeasurementSource, IDisposable
{
    private readonly IReadOnlyList<GuardedSource> _sources;
    private readonly SystemMonitor _monitor;

    public MeasurementSources(IReadOnlyList<GuardedSource> sources, ITemperatureSource temperatures)
    {
        _sources = sources;
        _monitor = new SystemMonitor(sources, temperatures);
    }

    public static MeasurementSources Create(EventReporter events)
    {
        return new MeasurementSources(
            [
                Guard(() => HardwareMonitorSource.OpenCpuAndRam(events)),
                Guard(() => HardwareMonitorSource.OpenGpus(events)),
                Guard(() => DiskSource.Open(events)),
            ],
            new TemperatureClient(events));

        GuardedSource Guard(Func<IMeasurementSource> open)
        {
            return new GuardedSource(open, events, SourceTimeouts.Default, TimeProvider.System);
        }
    }

    public IReadOnlyList<ComponentMeasurement> Read()
    {
        return _monitor.Read();
    }

    public void Dispose()
    {
        foreach (var source in _sources)
        {
            source.Dispose();
        }
    }
}
