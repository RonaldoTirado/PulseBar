using Pulsebar.Core.Levels;
using Pulsebar.Core.Measurements;
using Pulsebar.Core.Settings;

namespace Pulsebar.Core.Tests.Settings;

public class BarSettingsTests
{
    [Theory]
    [InlineData(Metric.Usage, 80, 95)]
    [InlineData(Metric.CpuTemperature, 80, 95)]
    [InlineData(Metric.GpuTemperature, 75, 85)]
    [InlineData(Metric.RamTemperature, 60, 80)]
    [InlineData(Metric.DiskTemperature, 70, 80)]
    public void DefaultThresholdsMatchTheDesign(Metric metric, int high, int critical)
    {
        Assert.Equal(new Thresholds(high, critical), BarSettings.Default.GetThresholds(metric));
    }

    [Fact]
    public void EveryMetricHasDefaultThresholds()
    {
        Assert.All(Enum.GetValues<Metric>(), metric => Assert.NotNull(BarSettings.Default.GetThresholds(metric)));
    }

    [Fact]
    public void DefaultOpacityIsEightyAndEverythingIsVisible()
    {
        Assert.Equal(80, BarSettings.Default.OpacityPercent);
        Assert.Empty(BarSettings.Default.Visibility.HiddenIds);
    }

    [Theory]
    [InlineData(Metric.Usage, 1, 2)]
    [InlineData(Metric.Usage, 99, 100)]
    [InlineData(Metric.CpuTemperature, 1, 150)]
    public void ValidThresholdsReplaceOnlyTheirMetric(Metric metric, int high, int critical)
    {
        Assert.True(BarSettings.Default.TryWithThresholds(metric, high, critical, out var updated));

        Assert.Equal(new Thresholds(high, critical), updated.GetThresholds(metric));
        Assert.All(
            Enum.GetValues<Metric>().Where(other => other != metric),
            other => Assert.Equal(BarSettings.Default.GetThresholds(other), updated.GetThresholds(other)));
        Assert.Equal(BarSettings.Default.OpacityPercent, updated.OpacityPercent);
    }

    [Theory]
    [InlineData(Metric.Usage, 0, 50)]
    [InlineData(Metric.Usage, 50, 50)]
    [InlineData(Metric.Usage, 60, 50)]
    [InlineData(Metric.Usage, 80, 101)]
    [InlineData(Metric.CpuTemperature, -5, 50)]
    [InlineData(Metric.DiskTemperature, 80, 151)]
    [InlineData(Metric.GpuTemperature, int.MinValue, int.MaxValue)]
    public void InvalidThresholdsAreRejected(Metric metric, int high, int critical)
    {
        Assert.False(BarSettings.Default.TryWithThresholds(metric, high, critical, out var updated));
        Assert.Null(updated);
    }

    [Theory]
    [InlineData(30)]
    [InlineData(100)]
    public void OpacityInsideTheRangeIsAccepted(int percent)
    {
        Assert.True(BarSettings.Default.TryWithOpacity(percent, out var updated));
        Assert.Equal(percent, updated.OpacityPercent);
    }

    [Theory]
    [InlineData(29)]
    [InlineData(101)]
    [InlineData(-1)]
    public void OpacityOutsideTheRangeIsRejected(int percent)
    {
        Assert.False(BarSettings.Default.TryWithOpacity(percent, out var updated));
        Assert.Null(updated);
    }

    [Fact]
    public void ChangesAccumulateWithoutModifyingTheOriginal()
    {
        var visibility = ComponentVisibility.FromHiddenIds(["gpu-2"]);

        Assert.True(BarSettings.Default.TryWithOpacity(50, out var withOpacity));
        Assert.True(withOpacity.WithVisibility(visibility).TryWithThresholds(Metric.Usage, 10, 20, out var updated));

        Assert.Equal(50, updated.OpacityPercent);
        Assert.Same(visibility, updated.Visibility);
        Assert.Equal(new Thresholds(10, 20), updated.GetThresholds(Metric.Usage));
        Assert.Equal(80, BarSettings.Default.OpacityPercent);
        Assert.Equal(new Thresholds(80, 95), BarSettings.Default.GetThresholds(Metric.Usage));
    }
}
