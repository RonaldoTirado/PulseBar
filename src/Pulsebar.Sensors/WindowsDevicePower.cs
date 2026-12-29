using System.Runtime.InteropServices;

namespace Pulsebar.Sensors;

internal sealed partial class WindowsDevicePower : IDevicePower
{
    private const int Success = 0;
    private const int PowerDataBufferBytes = 256;
    private const int MostRecentPowerStateOffset = 4;
    private const int PowerDeviceD3 = 4;

    private static readonly DevicePropertyKey PowerDataKey = new(
        new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"),
        32);

    public bool IsAsleep(string deviceId)
    {
        if (CM_Locate_DevNodeW(out var deviceNode, deviceId, 0) != Success)
        {
            return false;
        }

        Span<byte> powerData = stackalloc byte[PowerDataBufferBytes];
        var size = (uint)powerData.Length;
        var key = PowerDataKey;

        var result = CM_Get_DevNode_PropertyW(
            deviceNode,
            in key,
            out _,
            ref MemoryMarshal.GetReference(powerData),
            ref size,
            0);

        return result == Success
            && size >= MostRecentPowerStateOffset + sizeof(int)
            && MemoryMarshal.Read<int>(powerData[MostRecentPowerStateOffset..]) == PowerDeviceD3;
    }

    [LibraryImport("cfgmgr32.dll", StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial int CM_Locate_DevNodeW(out uint deviceNode, string deviceId, uint flags);

    [LibraryImport("cfgmgr32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial int CM_Get_DevNode_PropertyW(
        uint deviceNode,
        in DevicePropertyKey propertyKey,
        out uint propertyType,
        ref byte buffer,
        ref uint bufferSize,
        uint flags);

    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct DevicePropertyKey(Guid FormatId, uint PropertyId);
}
