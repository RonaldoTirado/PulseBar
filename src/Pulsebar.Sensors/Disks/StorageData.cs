using System.Buffers.Binary;
using System.Text;

namespace Pulsebar.Sensors.Disks;

internal static class StorageData
{
    private const int DescriptorHeaderBytes = 36;
    private const int RemovableMediaOffset = 10;
    private const int VendorOffset = 12;
    private const int ProductOffset = 16;
    private const int SerialNumberOffset = 24;
    private const int BusOffset = 28;

    private const int SeekPenaltyBytes = 9;
    private const int SeekPenaltyOffset = 8;

    private const int IdleTimeOffset = 32;
    private const int QueryTimeOffset = 56;
    private const int PerformanceBytes = 64;

    private const int SensorCountOffset = 12;
    private const int FirstTemperatureOffset = 26;
    private const int TemperatureBytes = 28;
    private const short TemperatureNotReported = short.MinValue;

    public static DiskDescriptor? ParseDescriptor(ReadOnlySpan<byte> data)
    {
        if (data.Length < DescriptorHeaderBytes)
        {
            return null;
        }

        var model = $"{ReadText(data, VendorOffset)} {ReadText(data, ProductOffset)}".Trim();

        return new DiskDescriptor(
            (StorageBus)BinaryPrimitives.ReadInt32LittleEndian(data[BusOffset..]),
            data[RemovableMediaOffset] != 0,
            model,
            ReadText(data, SerialNumberOffset));
    }

    public static bool ParseIsMechanical(ReadOnlySpan<byte> data)
    {
        return data.Length >= SeekPenaltyBytes && data[SeekPenaltyOffset] != 0;
    }

    public static DiskActivitySample? ParseActivity(ReadOnlySpan<byte> data)
    {
        return data.Length < PerformanceBytes
            ? null
            : new DiskActivitySample(
                BinaryPrimitives.ReadInt64LittleEndian(data[IdleTimeOffset..]),
                BinaryPrimitives.ReadInt64LittleEndian(data[QueryTimeOffset..]));
    }

    public static double? ParseTemperatureCelsius(ReadOnlySpan<byte> data)
    {
        if (data.Length < TemperatureBytes || BinaryPrimitives.ReadUInt16LittleEndian(data[SensorCountOffset..]) == 0)
        {
            return null;
        }

        var celsius = BinaryPrimitives.ReadInt16LittleEndian(data[FirstTemperatureOffset..]);

        return celsius == TemperatureNotReported ? null : celsius;
    }

    private static string ReadText(ReadOnlySpan<byte> data, int fieldOffset)
    {
        var textOffset = BinaryPrimitives.ReadUInt32LittleEndian(data[fieldOffset..]);

        if (textOffset < DescriptorHeaderBytes || textOffset >= data.Length)
        {
            return string.Empty;
        }

        var text = data[(int)textOffset..];
        var end = text.IndexOf((byte)0);

        return Encoding.ASCII.GetString(end < 0 ? text : text[..end]).Trim();
    }
}
