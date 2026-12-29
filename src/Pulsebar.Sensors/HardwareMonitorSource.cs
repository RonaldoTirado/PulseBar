using LibreHardwareMonitor.Hardware;
using Pulsebar.Core.Measurements;

namespace Pulsebar.Sensors;

public sealed class HardwareMonitorSource : IMeasurementSource, IDisposable
{
    private readonly Computer _computer;
    private readonly ComponentReader _reader;
    private readonly List<LibreHardware> _hardware;

    private HardwareMonitorSource(
        Computer computer,
        ISensorFailureReporter failures,
        params ComponentKind[] kinds)
    {
        _computer = computer;
        _reader = new ComponentReader(new WindowsDevicePower(), failures);
        _hardware =
        [
            .. computer.Hardware
                .Select(LibreHardware.TryCreate)
                .OfType<LibreHardware>()
                .Where(hardware => kinds.Contains(hardware.Component.Kind))
                .OrderByDescending(hardware => hardware.IsIntegratedGpu),
        ];
    }

    public static HardwareMonitorSource OpenCpuAndRam(ISensorFailureReporter failures)
    {
        var computer = new Computer { IsCpuEnabled = true, IsMemoryEnabled = true };
        computer.Open();

        return new HardwareMonitorSource(computer, failures, ComponentKind.Cpu, ComponentKind.Ram);
    }

    public static HardwareMonitorSource OpenGpus(ISensorFailureReporter failures)
    {
        // LibreHardwareMonitor only detects Intel GPUs when the CPU is enabled.
        var computer = new Computer { IsCpuEnabled = true, IsGpuEnabled = true };
        computer.Open();

        return new HardwareMonitorSource(computer, failures, ComponentKind.Gpu);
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
