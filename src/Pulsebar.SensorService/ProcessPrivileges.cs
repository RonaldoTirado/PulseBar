using System.ComponentModel;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Pulsebar.SensorService;

internal static partial class ProcessPrivileges
{
    private const string NeededPrivilege = "SeChangeNotifyPrivilege";
    private const uint TokenAdjustPrivileges = 0x20;
    private const uint TokenQuery = 0x8;
    private const int TokenPrivilegesClass = 3;
    private const uint PrivilegeRemoved = 0x4;

    public static void RemoveUnneeded()
    {
        using var token = OpenCurrentToken();
        var needed = FindNeededPrivilege();
        var privileges = ReadPrivileges(token);

        foreach (ref var privilege in GetEntries(privileges))
        {
            if (privilege.Luid != needed)
            {
                privilege.Attributes = PrivilegeRemoved;
            }
        }

        ThrowIfFailed(AdjustTokenPrivileges(
            token,
            false,
            ref MemoryMarshal.GetArrayDataReference(privileges),
            0,
            0,
            0));

        if (ReadLuids(token).Any(luid => luid != needed))
        {
            throw new InvalidOperationException("Some privileges could not be removed.");
        }
    }

    internal static IReadOnlyList<long> ReadCurrent()
    {
        using var token = OpenCurrentToken();

        return ReadLuids(token);
    }

    internal static long FindNeededPrivilege()
    {
        ThrowIfFailed(LookupPrivilegeValueW(null, NeededPrivilege, out var luid));

        return luid;
    }

    private static SafeAccessTokenHandle OpenCurrentToken()
    {
        ThrowIfFailed(OpenProcessToken(GetCurrentProcess(), TokenAdjustPrivileges | TokenQuery, out var token));

        return token;
    }

    private static List<long> ReadLuids(SafeAccessTokenHandle token)
    {
        var luids = new List<long>();

        foreach (var privilege in GetEntries(ReadPrivileges(token)))
        {
            luids.Add(privilege.Luid);
        }

        return luids;
    }

    private static byte[] ReadPrivileges(SafeAccessTokenHandle token)
    {
        GetTokenInformation(token, TokenPrivilegesClass, ref MemoryMarshal.GetReference<byte>([]), 0, out var size);
        var buffer = new byte[size];
        ThrowIfFailed(GetTokenInformation(
            token,
            TokenPrivilegesClass,
            ref MemoryMarshal.GetArrayDataReference(buffer),
            size,
            out _));

        return buffer;
    }

    private static Span<PrivilegeEntry> GetEntries(byte[] tokenPrivileges)
    {
        var count = MemoryMarshal.Read<int>(tokenPrivileges);

        return MemoryMarshal.Cast<byte, PrivilegeEntry>(tokenPrivileges.AsSpan(sizeof(int)))[..count];
    }

    private static void ThrowIfFailed(bool succeeded)
    {
        if (!succeeded)
        {
            throw new Win32Exception();
        }
    }

    [LibraryImport("kernel32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial nint GetCurrentProcess();

    [LibraryImport("advapi32.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool OpenProcessToken(nint process, uint access, out SafeAccessTokenHandle token);

    [LibraryImport("advapi32.dll", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool LookupPrivilegeValueW(string? systemName, string name, out long luid);

    [LibraryImport("advapi32.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetTokenInformation(
        SafeAccessTokenHandle token,
        int informationClass,
        ref byte information,
        int length,
        out int requiredLength);

    [LibraryImport("advapi32.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool AdjustTokenPrivileges(
        SafeAccessTokenHandle token,
        [MarshalAs(UnmanagedType.Bool)] bool disableAll,
        ref byte newState,
        int previousStateLength,
        nint previousState,
        nint requiredLength);

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    private struct PrivilegeEntry
    {
        public long Luid;
        public uint Attributes;
    }
}
