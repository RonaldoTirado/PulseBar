using Pulsebar.Core.Measurements;

namespace Pulsebar.Core.Tests.Measurements;

public class SystemMonitorTests
{
    private static readonly SystemTemperatures Temperatures = new(
        Reading.FromTemperatureCelsius(61),
        Reading.FromTemperatureCelsius(43));

    [Fact]
    public void CpuAndRamReceiveTheTemperaturesOfTheService()
    {
        var measurements = Read([Measure(ComponentKind.Cpu, "cpu")], [Measure(ComponentKind.Ram, "ram")]);

        Assert.Equal([61, 43], measurements.Select(measurement => measurement.Temperature.Value!.Value));
        Assert.All(measurements, measurement => Assert.Equal(20, measurement.Usage.Value));
    }

    [Fact]
    public void GpusAndDisksKeepTheirOwnState()
    {
        var asleep = ComponentMeasurement.Asleep(new Component(ComponentKind.Gpu, "gpu", "GPU"));
        var disk = Measure(ComponentKind.Disk, "disk");

        Assert.Equal([asleep, disk], Read([asleep], [disk]));
    }

    [Fact]
    public void TheOrderIsCpuGpuRamAndDisk()
    {
        var measurements = Read(
            [Measure(ComponentKind.Disk, "disk")],
            [
                Measure(ComponentKind.Ram, "ram"),
                Measure(ComponentKind.Gpu, "gpu-b"),
                Measure(ComponentKind.Gpu, "gpu-a"),
                Measure(ComponentKind.Cpu, "cpu"),
            ]);

        Assert.Equal(
            ["cpu", "gpu-b", "gpu-a", "ram", "disk"],
            measurements.Select(measurement => measurement.Component.Id));
    }

    private static IReadOnlyList<ComponentMeasurement> Read(params ComponentMeasurement[][] sources)
    {
        return new SystemMonitor([.. sources.Select(source => new FixedSource(source))], new FixedTemperatures()).Read();
    }

    private static ComponentMeasurement Measure(ComponentKind kind, string id)
    {
        return ComponentMeasurement.Active(
            new Component(kind, id, "Name"),
            Reading.FromUsagePercent(20),
            Reading.Unavailable);
    }

    private sealed class FixedSource(IReadOnlyList<ComponentMeasurement> measurements) : IMeasurementSource
    {
        public IReadOnlyList<ComponentMeasurement> Read()
        {
            return measurements;
        }
    }

    private sealed class FixedTemperatures : ITemperatureSource
    {
        public SystemTemperatures Read()
        {
            return Temperatures;
        }
    }
}
