using System.Buffers.Binary;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Pulsebar.Sensors.Disks;

internal sealed partial class WindowsDiskDevice : IDiskDevice
{
    private const uint NoAccess = 0;
    private const uint ShareReadAndWrite = 3;
    private const uint OpenExisting = 3;

    private const uint QueryPropertyCode = 0x2D1400;
    private const uint DiskPerformanceCode = 0x70020;

    private const int DeviceProperty = 0;
    private const int SeekPenaltyProperty = 7;
    private const int DeviceTemperatureProperty = 52;

    private const int PropertyQueryBytes = 12;
    private const int ResponseBytes = 4096;

    private readonly SafeFileHandle _handle;

    private WindowsDiskDevice(SafeFileHandle handle)
    {
        _handle = handle;
    }

    public static WindowsDiskDevice? TryOpen(int driveNumber)
    {
        var handle = CreateFileW(
            $@"\\.\PhysicalDrive{driveNumber}",
            NoAccess,
            ShareReadAndWrite,
            0,
            OpenExisting,
            0,
            0);

        if (!handle.IsInvalid)
        {
            return new WindowsDiskDevice(handle);
        }

        handle.Dispose();
        return null;
    }

    public DiskDescriptor? ReadDescriptor()
    {
        return StorageData.ParseDescriptor(QueryProperty(DeviceProperty));
    }

    public bool ReadIsMechanical()
    {
        return StorageData.ParseIsMechanical(QueryProperty(SeekPenaltyProperty));
    }

    public DiskActivitySample? ReadActivity()
    {
        return StorageData.ParseActivity(Send(DiskPerformanceCode, []));
    }

    public double? ReadTemperatureCelsius()
    {
        return StorageData.ParseTemperatureCelsius(QueryProperty(DeviceTemperatureProperty));
    }

    public void Dispose()
    {
        _handle.Dispose();
    }

    private ReadOnlySpan<byte> QueryProperty(int property)
    {
        Span<byte> query = stackalloc byte[PropertyQueryBytes];
        query.Clear();
        BinaryPrimitives.WriteInt32LittleEndian(query, property);

        return Send(QueryPropertyCode, query);
    }

    private ReadOnlySpan<byte> Send(uint code, scoped ReadOnlySpan<byte> input)
    {
        var response = new byte[ResponseBytes];

        return DeviceIoControl(_handle, code, input, input.Length, response, response.Length, out var written, 0)
            ? response.AsSpan(0, written)
            : [];
    }

    [LibraryImport("kernel32.dll", StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial SafeFileHandle CreateFileW(
        string fileName,
        uint desiredAccess,
        uint shareMode,
        nint securityAttributes,
        uint creationDisposition,
        uint flags,
        nint templateFile);

    [LibraryImport("kernel32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DeviceIoControl(
        SafeFileHandle device,
        uint controlCode,
        ReadOnlySpan<byte> input,
        int inputBytes,
        Span<byte> output,
        int outputBytes,
        out int writtenBytes,
        nint overlapped);
}
