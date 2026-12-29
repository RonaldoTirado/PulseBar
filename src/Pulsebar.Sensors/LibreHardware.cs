using LibreHardwareMonitor.Hardware;
using LibreHardwareMonitor.Hardware.Gpu;
using Pulsebar.Core.Measurements;

namespace Pulsebar.Sensors;

internal sealed class LibreHardware : IMonitoredHardware
{
    private const string TotalMemoryIdentifier = "/ram";

    private readonly IHardware _hardware;

    private LibreHardware(IHardware hardware, Component component, string? deviceId)
    {
        _hardware = hardware;
        Component = component;
        DeviceId = deviceId;
    }

    public Component Component { get; }

    public string? DeviceId { get; }

    public bool IsIntegratedGpu { get; private init; }

    public static LibreHardware? TryCreate(IHardware hardware)
    {
        var identifier = hardware.Identifier.ToString();

        return hardware switch
        {
            GenericGpu gpu => CreateGpu(gpu, identifier),
            { HardwareType: HardwareType.Cpu } => Create(hardware, ComponentKind.Cpu, identifier, CpuName.Shorten(hardware.Name)),
            { HardwareType: HardwareType.Memory } when identifier == TotalMemoryIdentifier =>
                Create(hardware, ComponentKind.Ram, identifier, "RAM"),
            _ => null,
        };
    }

    public IReadOnlyList<SensorSample> Refresh()
    {
        return FreshSensors.Read(_hardware);
    }

    private static LibreHardware CreateGpu(GenericGpu gpu, string identifier)
    {
        var deviceId = GpuDeviceId.Normalize(gpu.DeviceId);
        var component = new Component(ComponentKind.Gpu, deviceId ?? identifier, GpuName.Shorten(gpu.Name));

        return new LibreHardware(gpu, component, deviceId)
        {
            IsIntegratedGpu = GpuType.IsIntegrated(identifier, gpu.Name),
        };
    }

    private static LibreHardware Create(IHardware hardware, ComponentKind kind, string identifier, string name)
    {
        return new LibreHardware(hardware, new Component(kind, identifier, name), deviceId: null);
    }
}
