using LibreHardwareMonitor.Hardware;
using Pulsebar.Core.Measurements;

namespace Pulsebar.Sensors.Tests;

public class ComponentReaderTests
{
    private const string GpuDevice = "PCI\\GPU";

    private static readonly SensorSample[] GpuSensors =
    [
        new(SensorType.Load, "GPU Core", 30),
        new(SensorType.Temperature, "GPU Core", 55),
    ];

    [Fact]
    public void AnAsleepGpuIsNeverQueried()
    {
        var gpu = new FakeHardware(ComponentKind.Gpu, GpuSensors) { DeviceId = GpuDevice };

        var measurement = new ComponentReader(new FakeDevicePower(GpuDevice)).Read(gpu);

        Assert.True(measurement.IsAsleep);
        Assert.Equal(0, gpu.RefreshCount);
    }

    [Fact]
    public void AGpuIsMeasuredAgainWhenItWakesUp()
    {
        var gpu = new FakeHardware(ComponentKind.Gpu, GpuSensors) { DeviceId = GpuDevice };
        var power = new FakeDevicePower(GpuDevice);
        var reader = new ComponentReader(power);

        Assert.True(reader.Read(gpu).IsAsleep);
        power.AsleepDevices.Clear();
        var measurement = reader.Read(gpu);

        Assert.False(measurement.IsAsleep);
        Assert.Equal(30, measurement.Usage.Value);
        Assert.Equal(55, measurement.Temperature.Value);
    }

    [Fact]
    public void AGpuWithUnknownPowerStateIsMeasured()
    {
        var gpu = new FakeHardware(ComponentKind.Gpu, GpuSensors);

        Assert.Equal(30, new ComponentReader(new FakeDevicePower()).Read(gpu).Usage.Value);
    }

    [Theory]
    [InlineData(ComponentKind.Cpu, "CPU Total")]
    [InlineData(ComponentKind.Ram, "Memory")]
    public void CpuAndRamTemperaturesAreLeftToTheSensorService(ComponentKind kind, string loadName)
    {
        var hardware = new FakeHardware(
            kind,
            new SensorSample(SensorType.Load, loadName, 41),
            new SensorSample(SensorType.Temperature, "CPU Package", 50));

        var measurement = new ComponentReader(new FakeDevicePower()).Read(hardware);

        Assert.Equal(41, measurement.Usage.Value);
        Assert.Equal(Reading.Unavailable, measurement.Temperature);
    }

    [Fact]
    public void AFailingComponentIsReportedAsUnavailable()
    {
        var gpu = new FakeHardware(ComponentKind.Gpu) { Failure = new InvalidOperationException() };

        var measurement = new ComponentReader(new FakeDevicePower()).Read(gpu);

        Assert.Equal(gpu.Component, measurement.Component);
        Assert.Equal(Reading.Unavailable, measurement.Usage);
        Assert.Equal(Reading.Unavailable, measurement.Temperature);
    }
}
