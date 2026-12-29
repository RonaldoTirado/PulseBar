using LibreHardwareMonitor.Hardware;
using Pulsebar.Core.Measurements;

namespace Pulsebar.Sensors.Tests;

public class TemperatureReaderTests
{
    private readonly FakeFailureReporter _failures = new();

    [Fact]
    public void CpuAndRamTemperaturesAreRead()
    {
        var temperatures = Read(Cpu(61), MemoryModule(43));

        Assert.Equal(61, temperatures.Cpu.Value);
        Assert.Equal(43, temperatures.Ram.Value);
        Assert.Empty(_failures.FailedReads);
    }

    [Fact]
    public void TheHottestModuleRepresentsTheRam()
    {
        Assert.Equal(52, Read(MemoryModule(43), MemoryModule(52), MemoryModule(null)).Ram.Value);
    }

    [Fact]
    public void RamWithoutSensorIsUnsupportedAndNotAFailure()
    {
        var totalMemory = new FakeDriver(HardwareType.Memory, SensorType.Load, "Memory") { NextValue = 40 };

        Assert.Equal(Reading.Unsupported, Read(Cpu(61), totalMemory).Ram);
        Assert.Empty(_failures.FailedReads);
    }

    [Fact]
    public void AnUndetectedCpuIsAFailureButUndetectedRamIsNot()
    {
        Assert.Equal(new SystemTemperatures(Reading.Unavailable, Reading.Unsupported), Read());
        Assert.Equal((ComponentKind.Cpu, null), Assert.Single(_failures.FailedReads));
    }

    [Fact]
    public void ACpuThatDoesNotListItsTemperatureIsAFailure()
    {
        var cpu = new FakeDriver(HardwareType.Cpu, SensorType.Load, "CPU Total") { NextValue = 20 };

        Assert.Equal(Reading.Unavailable, Read(cpu).Cpu);
        Assert.Equal((ComponentKind.Cpu, null), Assert.Single(_failures.FailedReads));
    }

    [Fact]
    public void AValueThatStopsBeingRenewedIsReportedAsUnavailable()
    {
        var cpu = Cpu(61);
        Read(cpu);
        cpu.NextValue = null;

        Assert.Equal(Reading.Unavailable, Read(cpu).Cpu);
        Assert.Equal((ComponentKind.Cpu, null), Assert.Single(_failures.FailedReads));
    }

    [Fact]
    public void AFailingComponentIsReportedWithoutAffectingTheOther()
    {
        var cpu = Cpu(61);
        cpu.Failure = new InvalidOperationException();

        var temperatures = Read(cpu, MemoryModule(43));

        Assert.Equal(Reading.Unavailable, temperatures.Cpu);
        Assert.Equal(43, temperatures.Ram.Value);
        Assert.Equal((ComponentKind.Cpu, cpu.Failure), Assert.Single(_failures.FailedReads));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-20)]
    [InlineData(151)]
    [InlineData(float.NaN)]
    public void AnImpossibleTemperatureIsUnavailable(float celsius)
    {
        Assert.Equal(Reading.Unavailable, Read(Cpu(celsius)).Cpu);
    }

    private static FakeDriver Cpu(float? celsius)
    {
        return new FakeDriver(HardwareType.Cpu, SensorType.Temperature, "CPU Package") { NextValue = celsius };
    }

    private static FakeDriver MemoryModule(float? celsius)
    {
        return new FakeDriver(HardwareType.Memory, SensorType.Temperature, "DIMM #0") { NextValue = celsius };
    }

    private SystemTemperatures Read(params IHardware[] hardware)
    {
        return new TemperatureReader(_failures).Read(hardware);
    }
}
