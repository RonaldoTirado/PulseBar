using System.Security.Cryptography;
using System.Text;
using Pulsebar.Core.Measurements;

namespace Pulsebar.Sensors.Disks;

internal static class DiskIdentity
{
    private const string MechanicalName = "HDD";
    private const string SolidStateName = "SSD";

    public static IReadOnlyList<Component> Create(IReadOnlyList<DetectedDisk> disks)
    {
        return [.. disks.Select((disk, index) => new Component(ComponentKind.Disk, CreateId(disks, index), CreateName(disks, index)))];
    }

    private static string CreateName(IReadOnlyList<DetectedDisk> disks, int index)
    {
        var isMechanical = disks[index].IsMechanical;
        var name = isMechanical ? MechanicalName : SolidStateName;
        var sameType = disks.Count(disk => disk.IsMechanical == isMechanical);
        var position = disks.Take(index + 1).Count(disk => disk.IsMechanical == isMechanical);

        return sameType > 1 ? $"{name} {position}" : name;
    }

    private static string CreateId(IReadOnlyList<DetectedDisk> disks, int index)
    {
        var id = HashOf(disks[index].Descriptor);
        var previousTwins = disks.Take(index).Count(disk => HashOf(disk.Descriptor) == id);

        return previousTwins > 0 ? $"{id}-{previousTwins + 1}" : id;
    }

    private static string HashOf(DiskDescriptor descriptor)
    {
        var identity = Encoding.UTF8.GetBytes($"{descriptor.Model}\n{descriptor.SerialNumber}");

        return $"disk-{Convert.ToHexStringLower(SHA256.HashData(identity))[..16]}";
    }
}
