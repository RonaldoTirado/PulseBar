namespace Pulsebar.Sensors.Disks;

internal sealed record DiskDescriptor(StorageBus Bus, bool HasRemovableMedia, string Model, string SerialNumber)
{
    private static readonly StorageBus[] ExternalBuses =
    [
        StorageBus.FireWire,
        StorageBus.Usb,
        StorageBus.IScsi,
        StorageBus.SecureDigital,
        StorageBus.Virtual,
        StorageBus.FileBackedVirtual,
    ];

    public bool IsInternal => !HasRemovableMedia && !ExternalBuses.Contains(Bus);
}
