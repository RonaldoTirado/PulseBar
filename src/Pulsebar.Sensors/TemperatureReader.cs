using LibreHardwareMonitor.Hardware;
using Pulsebar.Core.Measurements;

namespace Pulsebar.Sensors;

internal sealed class TemperatureReader(ISensorFailureReporter failures)
{
    public SystemTemperatures Read(IEnumerable<IHardware> hardware)
    {
        var detected = hardware.ToList();
        var processors = detected.Where(item => item.HardwareType == HardwareType.Cpu).ToList();

        if (processors.Count == 0)
        {
            failures.ReportFailedRead(ComponentKind.Cpu, cause: null);
        }

        return new SystemTemperatures(
            processors.Count == 0 ? Reading.Unavailable : ReadHottest(ComponentKind.Cpu, processors),
            ReadHottest(ComponentKind.Ram, detected.Where(item => item.HardwareType == HardwareType.Memory)));
    }

    private Reading ReadHottest(ComponentKind kind, IEnumerable<IHardware> hardware)
    {
        var readings = hardware.Select(item => ReadOne(kind, item)).ToList();
        var available = readings.Where(reading => reading.Status == ReadingStatus.Available).ToList();

        if (available.Count > 0)
        {
            return available.MaxBy(reading => reading.Value);
        }

        return readings.Contains(Reading.Unavailable) ? Reading.Unavailable : Reading.Unsupported;
    }

    private Reading ReadOne(ComponentKind kind, IHardware hardware)
    {
        try
        {
            var reading = SensorSelection.SelectSystemTemperature(kind, FreshSensors.Read(hardware));

            if (reading == Reading.Unavailable)
            {
                failures.ReportFailedRead(kind, cause: null);
            }

            return reading;
        }
        catch (Exception exception)
        {
            failures.ReportFailedRead(kind, exception);
            return Reading.Unavailable;
        }
    }
}
