using Pulsebar.Core.Measurements;

namespace Pulsebar.Core.Tests.Measurements;

public class ComponentMeasurementTests
{
    [Fact]
    public void AnActiveComponentKeepsItsReadings()
    {
        var cpu = new Component(ComponentKind.Cpu, "cpu", "CPU");
        var usage = Reading.FromUsagePercent(23);
        var temperature = Reading.FromTemperatureCelsius(58);

        var measurement = ComponentMeasurement.Active(cpu, usage, temperature);

        Assert.Equal(cpu, measurement.Component);
        Assert.False(measurement.IsAsleep);
        Assert.Equal(usage, measurement.Usage);
        Assert.Equal(temperature, measurement.Temperature);
    }

    [Fact]
    public void AnAsleepGpuHasNoReadings()
    {
        var measurement = ComponentMeasurement.Asleep(new Component(ComponentKind.Gpu, "gpu-1", "GTX 1050"));

        Assert.True(measurement.IsAsleep);
        Assert.Equal(Reading.Unavailable, measurement.Usage);
        Assert.Equal(Reading.Unavailable, measurement.Temperature);
    }

    [Theory]
    [InlineData(ComponentKind.Cpu)]
    [InlineData(ComponentKind.Ram)]
    [InlineData(ComponentKind.Disk)]
    public void OnlyAGpuCanBeAsleep(ComponentKind kind)
    {
        var component = new Component(kind, "id", "Name");

        Assert.Throws<ArgumentException>(() => ComponentMeasurement.Asleep(component));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void AComponentWithoutIdOrNameIsRejected(string? text)
    {
        Assert.ThrowsAny<ArgumentException>(() => new Component(ComponentKind.Disk, text!, "Name"));
        Assert.ThrowsAny<ArgumentException>(() => new Component(ComponentKind.Disk, "id", text!));
    }
}
