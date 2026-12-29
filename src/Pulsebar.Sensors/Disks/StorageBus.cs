namespace Pulsebar.Sensors.Disks;

internal enum StorageBus
{
    Unknown = 0,
    FireWire = 4,
    Usb = 7,
    IScsi = 9,
    Sata = 11,
    SecureDigital = 12,
    Virtual = 14,
    FileBackedVirtual = 15,
    Nvme = 17,
}
