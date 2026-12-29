using Pulsebar.Sensors.Disks;

namespace Pulsebar.Sensors.Tests.Disks;

public class DiskIdentityTests
{
    [Fact]
    public void ASingleDiskOfEachTypeHasNoNumber()
    {
        Assert.Equal(["SSD", "HDD"], NamesOf(Disk("A", "1"), Disk("B", "2", isMechanical: true)));
    }

    [Fact]
    public void DisksOfTheSameTypeAreNumbered()
    {
        Assert.Equal(
            ["SSD 1", "HDD", "SSD 2"],
            NamesOf(Disk("A", "1"), Disk("B", "2", isMechanical: true), Disk("C", "3")));
    }

    [Fact]
    public void TheIdDoesNotDependOnThePosition()
    {
        var first = DiskIdentity.Create([Disk("A", "1"), Disk("B", "2")]);
        var swapped = DiskIdentity.Create([Disk("B", "2"), Disk("A", "1")]);

        Assert.Equal(first[0].Id, swapped[1].Id);
        Assert.Equal(first[1].Id, swapped[0].Id);
        Assert.NotEqual(first[0].Id, first[1].Id);
    }

    [Fact]
    public void TheIdDoesNotRevealTheSerialNumber()
    {
        var component = Assert.Single(DiskIdentity.Create([Disk("Model", "SERIAL123")]));

        Assert.DoesNotContain("SERIAL123", component.Id, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void IdenticalDisksWithoutSerialNumberHaveDifferentIds()
    {
        var components = DiskIdentity.Create([Disk("A", ""), Disk("A", ""), Disk("A", "")]);

        Assert.Equal(3, components.Select(component => component.Id).Distinct().Count());
    }

    [Theory]
    [InlineData(StorageBus.Nvme, false, true)]
    [InlineData(StorageBus.Sata, false, true)]
    [InlineData(StorageBus.Unknown, false, true)]
    [InlineData(StorageBus.Sata, true, false)]
    [InlineData(StorageBus.Usb, false, false)]
    [InlineData(StorageBus.SecureDigital, false, false)]
    [InlineData(StorageBus.Virtual, false, false)]
    [InlineData(StorageBus.FileBackedVirtual, false, false)]
    [InlineData(StorageBus.IScsi, false, false)]
    [InlineData(StorageBus.FireWire, false, false)]
    public void OnlyFixedDisksInsideTheComputerAreInternal(int bus, bool isRemovable, bool expected)
    {
        Assert.Equal(expected, new DiskDescriptor((StorageBus)bus, isRemovable, "Model", "Serial").IsInternal);
    }

    private static IEnumerable<string> NamesOf(params DetectedDisk[] disks)
    {
        return DiskIdentity.Create(disks).Select(component => component.Name);
    }

    private static DetectedDisk Disk(string model, string serialNumber, bool isMechanical = false)
    {
        return new DetectedDisk(
            new FakeDisk(),
            new DiskDescriptor(StorageBus.Nvme, false, model, serialNumber),
            isMechanical);
    }
}
