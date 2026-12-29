using Pulsebar.Sensors.Disks;

namespace Pulsebar.Sensors.Tests.Disks;

internal sealed class FakeDisk : IDiskDevice
{
    private long _idleTicks;
    private long _queryTicks;

    public DiskDescriptor? Descriptor { get; init; } = new(StorageBus.Nvme, false, "Model", "Serial");

    public bool IsMechanical { get; init; }

    public double? Temperature { get; set; } = 36;

    public bool IsFailing { get; set; }

    public bool IsDisposed { get; private set; }

    public void Advance(long elapsedTicks, long idleTicks)
    {
        _queryTicks += elapsedTicks;
        _idleTicks += idleTicks;
    }

    public DiskDescriptor? ReadDescriptor()
    {
        return Descriptor;
    }

    public bool ReadIsMechanical()
    {
        return IsMechanical;
    }

    public DiskActivitySample? ReadActivity()
    {
        return IsFailing ? null : new DiskActivitySample(_idleTicks, _queryTicks);
    }

    public double? ReadTemperatureCelsius()
    {
        return IsFailing ? null : Temperature;
    }

    public void Dispose()
    {
        IsDisposed = true;
    }
}
