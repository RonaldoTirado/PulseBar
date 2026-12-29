using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Pulsebar.Channel;

internal static partial class ClientLocation
{
    private const int LocalPipe = 229;
    private const int MaximumNameLength = 256;

    public static bool IsLocal(SafePipeHandle connection)
    {
        Span<char> computerName = stackalloc char[MaximumNameLength];

        var isRemote = GetNamedPipeClientComputerNameW(
            connection,
            ref MemoryMarshal.GetReference(computerName),
            MaximumNameLength * sizeof(char));

        return !isRemote && Marshal.GetLastPInvokeError() == LocalPipe;
    }

    [LibraryImport("kernel32.dll", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetNamedPipeClientComputerNameW(
        SafePipeHandle connection,
        ref char computerName,
        int computerNameBytes);
}
