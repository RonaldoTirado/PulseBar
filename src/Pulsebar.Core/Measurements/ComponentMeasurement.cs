namespace Pulsebar.Core.Measurements;

public sealed record ComponentMeasurement
{
    private ComponentMeasurement(ComponentKind kind, string name, bool isAsleep, Reading usage, Reading temperature)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        Kind = kind;
        Name = name;
        IsAsleep = isAsleep;
        Usage = usage;
        Temperature = temperature;
    }

    public ComponentKind Kind { get; }

    public string Name { get; }

    public bool IsAsleep { get; }

    public Reading Usage { get; }

    public Reading Temperature { get; }

    public static ComponentMeasurement Active(ComponentKind kind, string name, Reading usage, Reading temperature)
    {
        return new ComponentMeasurement(kind, name, isAsleep: false, usage, temperature);
    }

    public static ComponentMeasurement AsleepGpu(string name)
    {
        return new ComponentMeasurement(
            ComponentKind.Gpu,
            name,
            isAsleep: true,
            Reading.Unavailable,
            Reading.Unavailable);
    }
}
