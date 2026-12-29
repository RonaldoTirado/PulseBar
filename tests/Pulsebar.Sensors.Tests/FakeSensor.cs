using LibreHardwareMonitor.Hardware;

namespace Pulsebar.Sensors.Tests;

internal sealed class FakeSensor(IHardware hardware, SensorType type, string name) : ISensor
{
    public IControl Control => null!;

    public IHardware Hardware => hardware;

    public Identifier Identifier { get; } = new("fake", "sensor");

    public int Index => 0;

    public bool IsDefaultHidden => false;

    public float? Max { get; private set; }

    public float? Min { get; private set; }

    public string Name { get; set; } = name;

    public IReadOnlyList<IParameter> Parameters => [];

    public SensorType SensorType => type;

    public float? Value { get; private set; }

    public IEnumerable<LibreHardwareMonitor.Hardware.SensorValue> Values => [];

    public TimeSpan ValuesTimeWindow { get; set; }

    public void Renew(float value)
    {
        Value = value;
        Min = Min is null ? value : Math.Min(Min.Value, value);
        Max = Max is null ? value : Math.Max(Max.Value, value);
    }

    public void ResetMin()
    {
        Min = null;
    }

    public void ResetMax()
    {
        Max = null;
    }

    public void ClearValues()
    {
    }

    public void Accept(IVisitor visitor)
    {
    }

    public void Traverse(IVisitor visitor)
    {
    }
}
