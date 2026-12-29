using Pulsebar.Core.Measurements;

namespace Pulsebar.Sensors.Disks;

public sealed class DiskSource : IMeasurementSource, IDisposable
{
    private const int MaximumDrives = 64;

    private readonly IReadOnlyList<DiskReader> _readers;

    private DiskSource(IReadOnlyList<DiskReader> readers)
    {
        _readers = readers;
    }

    public static DiskSource Open(ISensorFailureReporter failures)
    {
        return Open(
            Enumerable.Range(0, MaximumDrives).Select(WindowsDiskDevice.TryOpen).OfType<IDiskDevice>(),
            failures);
    }

    public IReadOnlyList<ComponentMeasurement> Read()
    {
        return [.. _readers.Select(reader => reader.Read())];
    }

    public void Dispose()
    {
        foreach (var reader in _readers)
        {
            reader.Dispose();
        }
    }

    internal static DiskSource Open(IEnumerable<IDiskDevice> devices, ISensorFailureReporter failures)
    {
        var disks = devices.Select(DetectInternal).OfType<DetectedDisk>().ToList();
        var components = DiskIdentity.Create(disks);

        return new DiskSource(
            [.. disks.Zip(components, (disk, component) => new DiskReader(component, disk.Device, failures))]);
    }

    private static DetectedDisk? DetectInternal(IDiskDevice device)
    {
        if (device.ReadDescriptor() is { IsInternal: true } descriptor)
        {
            return new DetectedDisk(device, descriptor, device.ReadIsMechanical());
        }

        device.Dispose();
        return null;
    }
}
