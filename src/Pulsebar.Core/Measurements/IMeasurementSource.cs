namespace Pulsebar.Core.Measurements;

public interface IMeasurementSource
{
    IReadOnlyList<ComponentMeasurement> Read();
}
