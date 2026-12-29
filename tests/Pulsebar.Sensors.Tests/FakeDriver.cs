using LibreHardwareMonitor.Hardware;

namespace Pulsebar.Sensors.Tests;

internal sealed class FakeDriver : IHardware
{
    private readonly FakeSensor _sensor;

    public FakeDriver(
        HardwareType hardwareType = HardwareType.GpuNvidia,
        SensorType sensorType = SensorType.Load,
        string sensorName = "GPU Core")
    {
        HardwareType = hardwareType;
        _sensor = new FakeSensor(this, sensorType, sensorName);
    }

    public event SensorEventHandler? SensorAdded
    {
        add { }
        remove { }
    }

    public event SensorEventHandler? SensorRemoved
    {
        add { }
        remove { }
    }

    public float? NextValue { get; set; }

    public Exception? Failure { get; set; }

    public HardwareType HardwareType { get; }

    public Identifier Identifier { get; } = new("fake");

    public string Name { get; set; } = "Fake";

    public IHardware Parent => null!;

    public ISensor[] Sensors => [_sensor];

    public IHardware[] SubHardware => [];

    public IDictionary<string, string> Properties { get; } = new Dictionary<string, string>();

    public void Update()
    {
        if (Failure is not null)
        {
            throw Failure;
        }

        if (NextValue is float value)
        {
            _sensor.Renew(value);
        }
    }

    public string GetReport()
    {
        return string.Empty;
    }

    public void Accept(IVisitor visitor)
    {
    }

    public void Traverse(IVisitor visitor)
    {
    }
}
