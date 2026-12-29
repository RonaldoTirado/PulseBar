using LibreHardwareMonitor.Hardware;
using Pulsebar.Core.Measurements;

namespace Pulsebar.Sensors;

internal static class SensorSelection
{
    private const string CpuTotal = "CPU Total";
    private const string Memory = "Memory";
    private const string GpuCore = "GPU Core";
    private const string GpuEnginePrefix = "D3D ";
    private const string MemoryModulePrefix = "DIMM #";
    private const double FullLoadPercent = 100;

    private static readonly string[] CpuTemperaturesByPreference =
    [
        "CPU Package",
        "Core (Tctl/Tdie)",
        "Core (Tdie)",
        "Core (Tctl)",
        "Core Max",
    ];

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
        return SelectTemperature(sensors, name => name == GpuCore);
    }

    public static Reading SelectSystemTemperature(ComponentKind kind, IReadOnlyList<SensorSample> sensors)
    {
        return kind switch
        {
            ComponentKind.Cpu => SelectCpuTemperature(sensors),
            ComponentKind.Ram => SelectTemperature(
                sensors,
                name => name.StartsWith(MemoryModulePrefix, StringComparison.Ordinal)),
            _ => Reading.Unsupported,
        };
    }

    private static Reading SelectCpuTemperature(IReadOnlyList<SensorSample> sensors)
    {
        return CpuTemperaturesByPreference
            .Select(preferred => SelectTemperature(sensors, name => name == preferred))
            .FirstOrDefault(reading => reading.Status == ReadingStatus.Available, Reading.Unavailable);
    }

    private static Reading SelectTemperature(IReadOnlyList<SensorSample> sensors, Func<string, bool> matchesName)
    {
        var temperatures = sensors
            .Where(sensor => sensor.Type == SensorType.Temperature && matchesName(sensor.Name))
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
