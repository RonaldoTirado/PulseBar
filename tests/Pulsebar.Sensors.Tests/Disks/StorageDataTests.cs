using System.Buffers.Binary;
using System.Text;
using Pulsebar.Sensors.Disks;

namespace Pulsebar.Sensors.Tests.Disks;

public class StorageDataTests
{
    [Fact]
    public void ADescriptorIsParsed()
    {
        var data = CreateDescriptor(productOffset: 40, serialOffset: 50);
        Encoding.ASCII.GetBytes("KINGSTON \0 AB12 \0").CopyTo(data, 40);

        var descriptor = StorageData.ParseDescriptor(data);

        Assert.Equal(new DiskDescriptor(StorageBus.Nvme, false, "KINGSTON", "AB12"), descriptor);
    }

    [Theory]
    [InlineData(0u)]
    [InlineData(5u)]
    [InlineData(64u)]
    [InlineData(uint.MaxValue)]
    public void ATextOffsetOutsideTheDataIsEmpty(uint offset)
    {
        var descriptor = StorageData.ParseDescriptor(CreateDescriptor(offset, offset));

        Assert.Equal(string.Empty, descriptor!.Model);
        Assert.Equal(string.Empty, descriptor.SerialNumber);
    }

    [Fact]
    public void ATemperatureIsParsed()
    {
        Assert.Equal(36, StorageData.ParseTemperatureCelsius(CreateTemperature(sensorCount: 3, celsius: 36)));
    }

    [Theory]
    [InlineData(0, 36)]
    [InlineData(1, short.MinValue)]
    public void ATemperatureThatWasNotReportedIsMissing(ushort sensorCount, short celsius)
    {
        Assert.Null(StorageData.ParseTemperatureCelsius(CreateTemperature(sensorCount, celsius)));
    }

    [Fact]
    public void TruncatedDataIsRejected()
    {
        Assert.Null(StorageData.ParseDescriptor(new byte[35]));
        Assert.Null(StorageData.ParseActivity(new byte[63]));
        Assert.Null(StorageData.ParseTemperatureCelsius(new byte[27]));
        Assert.False(StorageData.ParseIsMechanical(new byte[8]));
        Assert.Null(StorageData.ParseDescriptor([]));
    }

    private static byte[] CreateDescriptor(uint productOffset, uint serialOffset)
    {
        var data = new byte[64];
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(16), productOffset);
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(24), serialOffset);
        BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(28), (int)StorageBus.Nvme);

        return data;
    }

    private static byte[] CreateTemperature(ushort sensorCount, short celsius)
    {
        var data = new byte[72];
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(12), sensorCount);
        BinaryPrimitives.WriteInt16LittleEndian(data.AsSpan(26), celsius);

        return data;
    }
}
