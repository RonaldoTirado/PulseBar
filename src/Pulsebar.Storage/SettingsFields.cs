using Pulsebar.Core.Measurements;
using Pulsebar.Core.Settings;

namespace Pulsebar.Storage;

internal static class SettingsFields
{
    public const string Thresholds = "thresholds";
    public const string High = "high";
    public const string Critical = "critical";
    public const string Background = "background";
    public const string RetiredOpacityPercent = "opacity_percent";
    public const string HiddenComponents = "hidden_components";
    public const string ReservesSpace = "reserves_space";
    public const string ShowsInternet = "shows_internet";
    public const string ShowsDateTime = "shows_date_time";
    public const string CentersWindow = "centers_window";
    public const string SearchesUpdates = "searches_updates";
    public const string TaskbarBackground = "taskbar_background";
    public const string Placement = "placement";
    public const string Anchor = "anchor";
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

    public static IReadOnlyList<KeyValuePair<BarAnchor, string>> Anchors { get; } =
    [
        new(BarAnchor.TopLeft, "top_left"),
        new(BarAnchor.TopCenter, "top_center"),
        new(BarAnchor.TopRight, "top_right"),
    ];

    public static IReadOnlyList<KeyValuePair<BarBackground, string>> Backgrounds { get; } =
    [
        new(BarBackground.Black, "black"),
        new(BarBackground.Transparent, "transparent"),
        new(BarBackground.SameAsTaskbar, "same_as_taskbar"),
    ];

    public static IReadOnlyList<KeyValuePair<TaskbarBackground, string>> TaskbarBackgrounds { get; } =
    [
        new(Core.Settings.TaskbarBackground.Normal, "normal"),
        new(Core.Settings.TaskbarBackground.Transparent, "transparent"),
        new(Core.Settings.TaskbarBackground.Black, "black"),
    ];
}
