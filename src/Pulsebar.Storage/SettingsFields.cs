using Pulsebar.Core.Measurements;

namespace Pulsebar.Storage;

internal static class SettingsFields
{
    public const string Thresholds = "thresholds";
    public const string High = "high";
    public const string Critical = "critical";
    public const string OpacityPercent = "opacity_percent";
    public const string HiddenComponents = "hidden_components";
    public const string Placement = "placement";
    public const string Monitor = "monitor";
    public const string Positions = "positions";
    public const string Left = "left";
    public const string Top = "top";

    public static IReadOnlyList<KeyValuePair<Metric, string>> Metrics { get; } =
    [
        new(Metric.Usage, "usage"),
        new(Metric.CpuTemperature, "cpu_temperature"),
        new(Metric.GpuTemperature, "gpu_temperature"),
        new(Metric.RamTemperature, "ram_temperature"),
        new(Metric.DiskTemperature, "disk_temperature"),
    ];
}
