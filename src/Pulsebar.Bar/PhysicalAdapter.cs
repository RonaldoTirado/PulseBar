using System.Runtime.InteropServices;

namespace Pulsebar.Bar;

internal static partial class PhysicalAdapter
{
    private const byte ConnectorPresent = 0x4;

    public static bool Exists(Guid adapterId)
    {
        var row = default(InterfaceRow);

        return ConvertInterfaceGuidToLuid(adapterId, out row.Luid) == 0
            && GetIfEntry2(ref row) == 0
            && (row.Flags & ConnectorPresent) != 0;
    }

    [LibraryImport("iphlpapi.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial uint ConvertInterfaceGuidToLuid(in Guid adapterId, out ulong luid);

    [LibraryImport("iphlpapi.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial uint GetIfEntry2(ref InterfaceRow row);

    [StructLayout(LayoutKind.Explicit, Size = 1352)]
    private struct InterfaceRow
    {
        [FieldOffset(0)]
        public ulong Luid;

        [FieldOffset(1152)]
        public byte Flags;
    }
}
