using Pulsebar.Core.Levels;
using Pulsebar.Core.Measurements;
using Pulsebar.Core.Settings;

namespace Pulsebar.Bar.Tests;

public class BarContentTests
{
    private static readonly Component Cpu = new(ComponentKind.Cpu, "cpu", "CPU");
    private static readonly Component Gpu = new(ComponentKind.Gpu, "gpu", "GTX 1050");
    private static readonly Component Disk = new(ComponentKind.Disk, "disk", "SSD");

    [Fact]
    public void EachValueHasItsUnitAndItsOwnLevel()
    {
        var segment = Create(Measure(Cpu, 23, 96));

        Assert.Equal(
            new BarSegment("CPU", new BarValue("23%", Level.Normal), new BarValue("96°", Level.Critical), false),
            segment);
    }

    [Theory]
    [InlineData(ComponentKind.Cpu, Metric.CpuTemperature)]
    [InlineData(ComponentKind.Gpu, Metric.GpuTemperature)]
    [InlineData(ComponentKind.Ram, Metric.RamTemperature)]
    [InlineData(ComponentKind.Disk, Metric.DiskTemperature)]
    public void EachKindUsesItsOwnTemperatureThresholds(ComponentKind kind, Metric metric)
    {
        var component = new Component(kind, "id", "Name");
        Assert.True(BarSettings.Default.TryWithThresholds(metric, 30, 40, out var settings));

        Assert.Equal(Level.High, Create(Measure(component, 10, 30), settings).Temperature!.Level);
        Assert.Equal(Level.Normal, Create(Measure(component, 10, 29), settings).Temperature!.Level);
    }

    [Fact]
    public void AMissingValueIsADash()
    {
        var segment = Create(ComponentMeasurement.Active(Cpu, Reading.Unavailable, Reading.Unavailable));

        Assert.Equal(new BarValue("–", Level.Normal), segment.Usage);
        Assert.Equal(new BarValue("–", Level.Normal), segment.Temperature);
    }

    [Fact]
    public void AComponentWithoutSensorShowsOnlyItsUsage()
    {
        var segment = Create(
            ComponentMeasurement.Active(Gpu, Reading.FromUsagePercent(6), Reading.Unsupported));

        Assert.Equal("6%", segment.Usage!.Text);
        Assert.Null(segment.Temperature);
    }

    [Fact]
    public void AnAsleepGpuHasNoValues()
    {
        Assert.Equal(new BarSegment("GTX 1050", null, null, true), Create(ComponentMeasurement.Asleep(Gpu)));
    }

    [Fact]
    public void HiddenComponentsAreNotShown()
    {
        var settings = BarSettings.Default.WithVisibility(ComponentVisibility.FromHiddenIds(["gpu"]));

        var segments = BarContent.Create([Measure(Cpu, 1, 40), Measure(Gpu, 2, 40), Measure(Disk, 3, 40)], settings);

        Assert.Equal(["CPU", "SSD"], segments.Select(segment => segment.Name));
    }

    private static BarSegment Create(ComponentMeasurement measurement, BarSettings? settings = null)
    {
        return Assert.Single(BarContent.Create([measurement], settings ?? BarSettings.Default));
    }

    private static ComponentMeasurement Measure(Component component, int usage, int celsius)
    {
        return ComponentMeasurement.Active(
            component,
            Reading.FromUsagePercent(usage),
            Reading.FromTemperatureCelsius(celsius));
    }
}
