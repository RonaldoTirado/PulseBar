using LibreHardwareMonitor.Hardware;
using Pulsebar.Core.Measurements;

namespace Pulsebar.Sensors;

public sealed class HardwareMonitorSource : IMeasurementSource, IDisposable
{
    private readonly Computer _computer;
    private readonly ComponentReader _reader = new(new WindowsDevicePower());
    private readonly List<LibreHardware> _hardware;

    private HardwareMonitorSource(Computer computer)
    {
        _computer = computer;
        _hardware = [.. computer.Hardware.Select(LibreHardware.TryCreate).OfType<LibreHardware>()];
    }

    public static HardwareMonitorSource Open()
    {
        var computer = new Computer
        {
            IsCpuEnabled = true,
            IsGpuEnabled = true,
            IsMemoryEnabled = true,
        };
        computer.Open();

        return new HardwareMonitorSource(computer);
    }

    public IReadOnlyList<ComponentMeasurement> Read()
    {
        return [.. _hardware.Select(_reader.Read)];
    }

    public void Dispose()
    {
        _computer.Close();
    }
}
