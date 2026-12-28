using Pulsebar.Core.Measurements;

namespace Pulsebar.Core.Tests.Measurements;

public class ComponentMeasurementTests
{
    [Fact]
    public void AnActiveComponentKeepsItsReadings()
    {
        var usage = Reading.FromUsagePercent(23);
        var temperature = Reading.FromTemperatureCelsius(58);

        var measurement = ComponentMeasurement.Active(ComponentKind.Cpu, "CPU", usage, temperature);

        Assert.Equal(ComponentKind.Cpu, measurement.Kind);
        Assert.Equal("CPU", measurement.Name);
        Assert.False(measurement.IsAsleep);
        Assert.Equal(usage, measurement.Usage);
        Assert.Equal(temperature, measurement.Temperature);
    }

    [Fact]
    public void AnAsleepGpuHasNoReadings()
    {
        var measurement = ComponentMeasurement.AsleepGpu("GTX 1050");

        Assert.Equal(ComponentKind.Gpu, measurement.Kind);
        Assert.True(measurement.IsAsleep);
        Assert.Equal(Reading.Unavailable, measurement.Usage);
        Assert.Equal(Reading.Unavailable, measurement.Temperature);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void AComponentWithoutNameIsRejected(string? name)
    {
        Assert.ThrowsAny<ArgumentException>(
            () => ComponentMeasurement.Active(ComponentKind.Disk, name!, Reading.Unavailable, Reading.Unsupported));
        Assert.ThrowsAny<ArgumentException>(() => ComponentMeasurement.AsleepGpu(name!));
    }
}
