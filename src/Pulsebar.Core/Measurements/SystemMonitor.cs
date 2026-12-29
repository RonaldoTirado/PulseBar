namespace Pulsebar.Core.Measurements;

public sealed class SystemMonitor(IReadOnlyList<IMeasurementSource> sources, ITemperatureSource temperatures)
    : IMeasurementSource
{
    public IReadOnlyList<ComponentMeasurement> Read()
    {
        var measurements = sources.SelectMany(source => source.Read()).ToList();
        var systemTemperatures = temperatures.Read();

        return
        [
            .. measurements
                .Select(measurement => AddTemperature(measurement, systemTemperatures))
                .OrderBy(measurement => measurement.Component.Kind),
        ];
    }

    private static ComponentMeasurement AddTemperature(ComponentMeasurement measurement, SystemTemperatures temperatures)
    {
        return measurement.Component.Kind switch
        {
            ComponentKind.Cpu => WithTemperature(measurement, temperatures.Cpu),
            ComponentKind.Ram => WithTemperature(measurement, temperatures.Ram),
            _ => measurement,
        };
    }

    private static ComponentMeasurement WithTemperature(ComponentMeasurement measurement, Reading temperature)
    {
        return ComponentMeasurement.Active(measurement.Component, measurement.Usage, temperature);
    }
}
