using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using Pulsebar.Core.Levels;
using Pulsebar.Core.Measurements;

namespace Pulsebar.Core.Settings;

public sealed record BarSettings
{
    public const int MinimumOpacityPercent = 0;
    public const int MaximumOpacityPercent = 100;
    public const int MinimumThreshold = 1;

    private const int DefaultOpacityPercent = 100;

    private BarSettings()
    {
    }

    public static BarSettings Default { get; } = new();

    public int OpacityPercent { get; private init; } = DefaultOpacityPercent;

    public ComponentVisibility Visibility { get; private init; } = ComponentVisibility.AllVisible;

    public BarPlacement Placement { get; private init; } = BarPlacement.Initial;

    public bool ReservesSpace { get; private init; }

    public bool ShowsInternet { get; private init; } = true;

    public bool ShowsDateTime { get; private init; } = true;

    public bool CentersWindow { get; private init; } = true;

    public bool SearchesUpdates { get; private init; } = true;

    public TaskbarBackground TaskbarBackground { get; private init; } = TaskbarBackground.Normal;

    private ImmutableDictionary<Metric, Thresholds> ThresholdsByMetric { get; init; } =
        new Dictionary<Metric, Thresholds>
        {
            [Metric.Usage] = new(high: 60, critical: 80),
            [Metric.CpuTemperature] = new(high: 60, critical: 80),
            [Metric.GpuTemperature] = new(high: 60, critical: 80),
            [Metric.RamTemperature] = new(high: 60, critical: 80),
            [Metric.DiskTemperature] = new(high: 60, critical: 80),
        }.ToImmutableDictionary();

    public static int GetMaximumThreshold(Metric metric)
    {
        return ValueRange.For(metric).Maximum;
    }

    public Thresholds GetThresholds(Metric metric)
    {
        return ThresholdsByMetric[metric];
    }

    public bool TryWithThresholds(
        Metric metric,
        int high,
        int critical,
        [NotNullWhen(true)] out BarSettings? updated)
    {
        var isValid = high >= MinimumThreshold
            && high < critical
            && critical <= GetMaximumThreshold(metric);

        updated = isValid
            ? this with { ThresholdsByMetric = ThresholdsByMetric.SetItem(metric, new Thresholds(high, critical)) }
            : null;

        return isValid;
    }

    public bool TryWithOpacity(int percent, [NotNullWhen(true)] out BarSettings? updated)
    {
        var isValid = percent is >= MinimumOpacityPercent and <= MaximumOpacityPercent;

        updated = isValid ? this with { OpacityPercent = percent } : null;

        return isValid;
    }

    public BarSettings WithVisibility(ComponentVisibility visibility)
    {
        return this with { Visibility = visibility };
    }

    public BarSettings WithPlacement(BarPlacement placement)
    {
        return this with { Placement = placement };
    }

    public BarSettings WithReservedSpace(bool reservesSpace)
    {
        return this with { ReservesSpace = reservesSpace };
    }

    public BarSettings WithInternet(bool isShown)
    {
        return this with { ShowsInternet = isShown };
    }

    public BarSettings WithDateTime(bool isShown)
    {
        return this with { ShowsDateTime = isShown };
    }

    public BarSettings WithWindowCentering(bool isEnabled)
    {
        return this with { CentersWindow = isEnabled };
    }

    public BarSettings WithUpdateSearch(bool isEnabled)
    {
        return this with { SearchesUpdates = isEnabled };
    }

    public BarSettings WithTaskbarBackground(TaskbarBackground background)
    {
        return this with { TaskbarBackground = background };
    }
}
