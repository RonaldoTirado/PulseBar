using Pulsebar.Core.Levels;
using Pulsebar.Core.Measurements;
using Pulsebar.Core.Settings;

namespace Pulsebar.Core.Tests.Settings;

public class BarSettingsTests
{
    [Theory]
    [InlineData(Metric.Usage, 60, 80)]
    [InlineData(Metric.CpuTemperature, 60, 80)]
    [InlineData(Metric.GpuTemperature, 60, 80)]
    [InlineData(Metric.RamTemperature, 60, 80)]
    [InlineData(Metric.DiskTemperature, 60, 80)]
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
    public void DefaultOpacityIsFullAndEverythingIsVisible()
    {
        Assert.Equal(100, BarSettings.Default.OpacityPercent);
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
    [InlineData(0)]
    [InlineData(100)]
    public void OpacityInsideTheRangeIsAccepted(int percent)
    {
        Assert.True(BarSettings.Default.TryWithOpacity(percent, out var updated));
        Assert.Equal(percent, updated.OpacityPercent);
    }

    [Theory]
    [InlineData(101)]
    [InlineData(-1)]
    public void OpacityOutsideTheRangeIsRejected(int percent)
    {
        Assert.False(BarSettings.Default.TryWithOpacity(percent, out var updated));
        Assert.Null(updated);
    }

    [Fact]
    public void SpaceIsNotReservedUntilTheUserAsksForIt()
    {
        var updated = BarSettings.Default.WithReservedSpace(true);

        Assert.False(BarSettings.Default.ReservesSpace);
        Assert.True(updated.ReservesSpace);
        Assert.False(updated.WithReservedSpace(false).ReservesSpace);
    }

    [Fact]
    public void OtherChangesKeepTheReservedSpace()
    {
        var settings = BarSettings.Default.WithReservedSpace(true);

        Assert.True(settings.TryWithOpacity(50, out var withOpacity));
        Assert.True(settings.TryWithThresholds(Metric.Usage, 10, 20, out var withThresholds));

        Assert.True(withOpacity.ReservesSpace);
        Assert.True(withThresholds.ReservesSpace);
        Assert.True(settings.WithVisibility(ComponentVisibility.AllVisible).ReservesSpace);
        Assert.True(settings.WithPlacement(BarPlacement.Initial).ReservesSpace);
    }

    [Fact]
    public void ReservingSpaceKeepsTheOtherSettings()
    {
        Assert.True(BarPosition.TryCreate(300, 20, out var position));
        Assert.True(BarSettings.Default.TryWithOpacity(50, out var settings));
        settings = settings
            .WithVisibility(ComponentVisibility.FromHiddenIds(["gpu-2"]))
            .WithPlacement(BarPlacement.Initial.With("monitor-2", position));

        var updated = settings.WithReservedSpace(true);

        Assert.Equal(50, updated.OpacityPercent);
        Assert.Same(settings.Visibility, updated.Visibility);
        Assert.Same(settings.Placement, updated.Placement);
        Assert.Equal(settings.GetThresholds(Metric.Usage), updated.GetThresholds(Metric.Usage));
    }

    [Fact]
    public void InternetAndDateTimeAreShownAndHiddenSeparately()
    {
        var withoutInternet = BarSettings.Default.WithInternet(false);
        var withoutDateTime = BarSettings.Default.WithDateTime(false);

        Assert.True(BarSettings.Default.ShowsInternet);
        Assert.True(BarSettings.Default.ShowsDateTime);
        Assert.Equal((false, true), (withoutInternet.ShowsInternet, withoutInternet.ShowsDateTime));
        Assert.Equal((true, false), (withoutDateTime.ShowsInternet, withoutDateTime.ShowsDateTime));
        Assert.True(withoutInternet.WithInternet(true).ShowsInternet);
        Assert.False(withoutInternet.WithReservedSpace(true).ShowsInternet);
    }

    [Fact]
    public void WindowCenteringIsOnUntilTheUserTurnsItOff()
    {
        var withoutCentering = BarSettings.Default.WithWindowCentering(false);

        Assert.True(BarSettings.Default.CentersWindow);
        Assert.False(withoutCentering.CentersWindow);
        Assert.False(withoutCentering.WithReservedSpace(true).CentersWindow);
    }

    [Fact]
    public void UpdatesAreSearchedUntilTheUserTurnsItOff()
    {
        var withoutSearch = BarSettings.Default.WithUpdateSearch(false);

        Assert.True(BarSettings.Default.SearchesUpdates);
        Assert.False(withoutSearch.SearchesUpdates);
        Assert.False(withoutSearch.WithReservedSpace(true).SearchesUpdates);
    }

    [Fact]
    public void TheTaskbarKeepsItsNormalBackgroundUntilTheUserChoosesAnother()
    {
        var updated = BarSettings.Default.WithTaskbarBackground(TaskbarBackground.Black);

        Assert.Equal(TaskbarBackground.Normal, BarSettings.Default.TaskbarBackground);
        Assert.Equal(TaskbarBackground.Black, updated.TaskbarBackground);
        Assert.Equal(TaskbarBackground.Black, updated.WithReservedSpace(true).TaskbarBackground);
        Assert.False(updated.ReservesSpace);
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
        Assert.Equal(100, BarSettings.Default.OpacityPercent);
        Assert.Equal(new Thresholds(60, 80), BarSettings.Default.GetThresholds(Metric.Usage));
    }
}
