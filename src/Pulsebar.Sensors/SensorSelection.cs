using LibreHardwareMonitor.Hardware;
using Pulsebar.Core.Measurements;

namespace Pulsebar.Sensors;

internal static class SensorSelection
{
    private const string CpuTotal = "CPU Total";
    private const string Memory = "Memory";
    private const string GpuCore = "GPU Core";
    private const string GpuEnginePrefix = "D3D ";
    private const double FullLoadPercent = 100;

    public static Reading SelectUsage(ComponentKind kind, IReadOnlyList<SensorSample> sensors)
    {
        var percent = kind switch
        {
            ComponentKind.Cpu => FindLoad(sensors, CpuTotal),
            ComponentKind.Ram => FindLoad(sensors, Memory),
            ComponentKind.Gpu => FindLoad(sensors, GpuCore) ?? FindBusiestGpuEngine(sensors),
            _ => null,
        };

        return Reading.FromUsagePercent(percent);
    }

    public static Reading SelectGpuTemperature(IReadOnlyList<SensorSample> sensors)
    {
        var temperatures = sensors
            .Where(sensor => sensor.Type == SensorType.Temperature && sensor.Name == GpuCore)
            .ToList();

        return temperatures.Count > 0
            ? Reading.FromTemperatureCelsius(temperatures[0].Value)
            : Reading.Unsupported;
    }

    private static double? FindLoad(IReadOnlyList<SensorSample> sensors, string name)
    {
        return sensors.FirstOrDefault(sensor => sensor.Type == SensorType.Load && sensor.Name == name).Value;
    }

    private static double? FindBusiestGpuEngine(IReadOnlyList<SensorSample> sensors)
    {
        var busiest = sensors
            .Where(sensor => sensor.Type == SensorType.Load
                && sensor.Name.StartsWith(GpuEnginePrefix, StringComparison.Ordinal))
            .Max(sensor => sensor.Value);

        return busiest > FullLoadPercent ? FullLoadPercent : busiest;
    }
}
