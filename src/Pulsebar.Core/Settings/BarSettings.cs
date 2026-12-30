using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using Pulsebar.Core.Levels;
using Pulsebar.Core.Measurements;

namespace Pulsebar.Core.Settings;

public sealed class BarSettings
{
    public const int MinimumOpacityPercent = 30;
    public const int MaximumOpacityPercent = 100;
    public const int MinimumThreshold = 1;

    private const int DefaultOpacityPercent = 80;

    private readonly ImmutableDictionary<Metric, Thresholds> _thresholds;

    private BarSettings(
        ImmutableDictionary<Metric, Thresholds> thresholds,
        int opacityPercent,
        ComponentVisibility visibility,
        BarPlacement placement,
        bool reservesSpace)
    {
        _thresholds = thresholds;
        OpacityPercent = opacityPercent;
        Visibility = visibility;
        Placement = placement;
        ReservesSpace = reservesSpace;
    }

    public static BarSettings Default { get; } = new(
        new Dictionary<Metric, Thresholds>
        {
            [Metric.Usage] = new(high: 60, critical: 80),
            [Metric.CpuTemperature] = new(high: 60, critical: 80),
            [Metric.GpuTemperature] = new(high: 60, critical: 80),
            [Metric.RamTemperature] = new(high: 60, critical: 80),
            [Metric.DiskTemperature] = new(high: 60, critical: 80),
        }.ToImmutableDictionary(),
        DefaultOpacityPercent,
        ComponentVisibility.AllVisible,
        BarPlacement.Initial,
        reservesSpace: false);

    public int OpacityPercent { get; }

    public ComponentVisibility Visibility { get; }

    public BarPlacement Placement { get; }

    public bool ReservesSpace { get; }

    public static int GetMaximumThreshold(Metric metric)
    {
        return ValueRange.For(metric).Maximum;
    }

    public Thresholds GetThresholds(Metric metric)
    {
        return _thresholds[metric];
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
            ? new BarSettings(
                _thresholds.SetItem(metric, new Thresholds(high, critical)),
                OpacityPercent,
                Visibility,
                Placement,
                ReservesSpace)
            : null;

        return isValid;
    }

    public bool TryWithOpacity(int percent, [NotNullWhen(true)] out BarSettings? updated)
    {
        var isValid = percent is >= MinimumOpacityPercent and <= MaximumOpacityPercent;

        updated = isValid ? new BarSettings(_thresholds, percent, Visibility, Placement, ReservesSpace) : null;

        return isValid;
    }

    public BarSettings WithVisibility(ComponentVisibility visibility)
    {
        return new BarSettings(_thresholds, OpacityPercent, visibility, Placement, ReservesSpace);
    }

    public BarSettings WithPlacement(BarPlacement placement)
    {
        return new BarSettings(_thresholds, OpacityPercent, Visibility, placement, ReservesSpace);
    }

    public BarSettings WithReservedSpace(bool reservesSpace)
    {
        return new BarSettings(_thresholds, OpacityPercent, Visibility, Placement, reservesSpace);
    }
}
