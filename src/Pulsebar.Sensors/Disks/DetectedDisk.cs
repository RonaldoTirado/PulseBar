namespace Pulsebar.Sensors.Disks;

internal sealed record DetectedDisk(IDiskDevice Device, DiskDescriptor Descriptor, bool IsMechanical);
