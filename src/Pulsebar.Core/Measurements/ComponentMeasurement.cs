namespace Pulsebar.Core.Measurements;

public sealed record ComponentMeasurement
{
    private ComponentMeasurement(Component component, bool isAsleep, Reading usage, Reading temperature)
    {
        Component = component;
        IsAsleep = isAsleep;
        Usage = usage;
        Temperature = temperature;
    }

    public Component Component { get; }

    public bool IsAsleep { get; }

    public Reading Usage { get; }

    public Reading Temperature { get; }

    public static ComponentMeasurement Active(Component component, Reading usage, Reading temperature)
    {
        return new ComponentMeasurement(component, isAsleep: false, usage, temperature);
    }

    public static ComponentMeasurement Asleep(Component gpu)
    {
        if (gpu.Kind != ComponentKind.Gpu)
        {
            throw new ArgumentException("Only a GPU can be asleep.", nameof(gpu));
        }

        return new ComponentMeasurement(gpu, isAsleep: true, Reading.Unavailable, Reading.Unavailable);
    }

    public ComponentMeasurement WithoutValues()
    {
        var temperature = Temperature == Reading.Unsupported ? Reading.Unsupported : Reading.Unavailable;

        return Active(Component, Reading.Unavailable, temperature);
    }
}
