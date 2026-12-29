using Pulsebar.Core.Measurements;
using Pulsebar.Sensors.Disks;

namespace Pulsebar.Sensors.Tests.Disks;

public class DiskSourceTests
{
    [Fact]
    public void ActivityIsTheBusyTimeSinceThePreviousRead()
    {
        var disk = new FakeDisk();
        using var source = DiskSource.Open([disk]);

        disk.Advance(elapsedTicks: 1000, idleTicks: 750);
        Assert.Equal(25, Assert.Single(source.Read()).Usage.Value);

        disk.Advance(elapsedTicks: 1000, idleTicks: 0);
        Assert.Equal(100, Assert.Single(source.Read()).Usage.Value);
    }

    [Fact]
    public void ActivityIsUnavailableUntilTimePasses()
    {
        using var source = DiskSource.Open([new FakeDisk()]);

        Assert.Equal(Reading.Unavailable, Assert.Single(source.Read()).Usage);
    }

    [Fact]
    public void AFailingDiskIsUnavailableAndRecovers()
    {
        var disk = new FakeDisk();
        using var source = DiskSource.Open([disk]);
        source.Read();

        disk.IsFailing = true;
        var failed = Assert.Single(source.Read());
        Assert.Equal(Reading.Unavailable, failed.Usage);
        Assert.Equal(Reading.Unavailable, failed.Temperature);

        disk.IsFailing = false;
        source.Read();
        disk.Advance(elapsedTicks: 1000, idleTicks: 500);
        var recovered = Assert.Single(source.Read());
        Assert.Equal(50, recovered.Usage.Value);
        Assert.Equal(36, recovered.Temperature.Value);
    }

    [Fact]
    public void ADiskWithoutTemperatureSensorDoesNotSupportIt()
    {
        using var source = DiskSource.Open([new FakeDisk { Temperature = null }]);

        Assert.Equal(Reading.Unsupported, Assert.Single(source.Read()).Temperature);
    }

    [Fact]
    public void ATemperatureThatFailsAtStartupAppearsWhenTheDiskReportsIt()
    {
        var disk = new FakeDisk { Temperature = null };
        using var source = DiskSource.Open([disk]);
        source.Read();

        disk.Temperature = 40;
        Assert.Equal(40, Assert.Single(source.Read()).Temperature.Value);

        disk.Temperature = null;
        Assert.Equal(Reading.Unavailable, Assert.Single(source.Read()).Temperature);
    }

    [Fact]
    public void ExternalAndUnreadableDisksAreClosedAndIgnored()
    {
        var usb = new FakeDisk { Descriptor = new DiskDescriptor(StorageBus.Usb, false, "Usb", "1") };
        var unreadable = new FakeDisk { Descriptor = null };
        var nvme = new FakeDisk();

        using var source = DiskSource.Open([usb, unreadable, nvme]);

        Assert.Single(source.Read());
        Assert.True(usb.IsDisposed);
        Assert.True(unreadable.IsDisposed);
        Assert.False(nvme.IsDisposed);
    }

    [Fact]
    public void DisposingTheSourceClosesItsDisks()
    {
        var disk = new FakeDisk();

        DiskSource.Open([disk]).Dispose();

        Assert.True(disk.IsDisposed);
    }

    [Theory]
    [InlineData(1000, 1200, 0.0)]
    [InlineData(0, 0, null)]
    [InlineData(-5, 0, null)]
    [InlineData(1000, -1, null)]
    public void InconsistentCountersNeverGiveAnImpossibleActivity(long elapsed, long idle, double? expected)
    {
        var previous = new DiskActivitySample(IdleTicks: 5000, QueryTicks: 9000);
        var current = new DiskActivitySample(previous.IdleTicks + idle, previous.QueryTicks + elapsed);

        Assert.Equal(expected, current.GetActivityPercentSince(previous));
    }
}
