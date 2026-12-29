using LibreHardwareMonitor.Hardware;
using Pulsebar.Core.Measurements;

namespace Pulsebar.Sensors.Tests;

public class SensorSelectionTests
{
    [Fact]
    public void AGpuWithoutTotalLoadUsesItsBusiestEngine()
    {
        SensorSample[] sensors =
        [
            new(SensorType.Load, "D3D 3D", 4),
            new(SensorType.Load, "D3D Video Decode", 37),
            new(SensorType.Load, "D3D Copy", null),
            new(SensorType.Load, "GPU Memory", 90),
        ];

        Assert.Equal(37, SensorSelection.SelectUsage(ComponentKind.Gpu, sensors).Value);
    }

    [Fact]
    public void ASaturatedEngineSlightlyAboveOneHundredIsOneHundred()
    {
        SensorSample[] sensors = [new(SensorType.Load, "D3D 3D", 100.6)];

        Assert.Equal(100, SensorSelection.SelectUsage(ComponentKind.Gpu, sensors).Value);
    }

    [Fact]
    public void AGpuWithTotalLoadIgnoresItsEngines()
    {
        SensorSample[] sensors = [new(SensorType.Load, "D3D 3D", 90), new(SensorType.Load, "GPU Core", 12)];

        Assert.Equal(12, SensorSelection.SelectUsage(ComponentKind.Gpu, sensors).Value);
    }

    [Theory]
    [InlineData(ComponentKind.Cpu)]
    [InlineData(ComponentKind.Gpu)]
    [InlineData(ComponentKind.Ram)]
    public void UsageIsUnavailableWithoutItsSensor(ComponentKind kind)
    {
        SensorSample[] sensors = [new(SensorType.Temperature, "CPU Total", 50), new(SensorType.Load, "Other", 50)];

        Assert.Equal(Reading.Unavailable, SensorSelection.SelectUsage(kind, sensors));
    }

    [Fact]
    public void AGpuWithoutTemperatureSensorDoesNotSupportIt()
    {
        SensorSample[] sensors = [new(SensorType.Load, "GPU Core", 50)];

        Assert.Equal(Reading.Unsupported, SensorSelection.SelectGpuTemperature(sensors));
    }

    [Fact]
    public void AGpuTemperatureSensorWithoutValueIsUnavailable()
    {
        SensorSample[] sensors = [new(SensorType.Temperature, "GPU Core", null)];

        Assert.Equal(Reading.Unavailable, SensorSelection.SelectGpuTemperature(sensors));
    }
}
