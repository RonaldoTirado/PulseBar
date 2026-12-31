using System.Runtime.InteropServices;

namespace Pulsebar.Bar;

internal sealed partial class TrayIcon
{
    private const int NotifyAdd = 0;
    private const int NotifyModify = 1;
    private const int NotifyDelete = 2;
    private const int NotifySetVersion = 4;
    private const int NotifyVersion = 4;
    private const int HasMessage = 0x1;
    private const int HasIcon = 0x2;
    private const int HasTooltip = 0x4;
    private const int ShowsTooltip = 0x80;
    private const int TipLength = 128;
    private const int SmallIconWidth = 49;
    private const int IconImage = 1;
    private const int MenuItemChecked = 0x8;
    private const int MenuItemOpensSubmenu = 0x10;
    private const int MenuReturnsCommand = 0x180;
    private const int MenuAboveCursor = 0x20;

    [LibraryImport("shell32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool Shell_NotifyIconW(int action, ref NotifyIconData data);

    [LibraryImport("kernel32.dll", StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial nint GetModuleHandleW(string? name);

    [LibraryImport("user32.dll", StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial int RegisterWindowMessageW(string name);

    [LibraryImport("user32.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial nint LoadImageW(nint module, nint resource, int type, int width, int height, int flags);

    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DestroyIcon(nint icon);

    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial int GetDpiForSystem();

    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial int GetSystemMetricsForDpi(int metric, int dpi);

    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial nint CreatePopupMenu();

    [LibraryImport("user32.dll", StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool AppendMenuW(nint menu, int flags, nint id, string text);

    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetForegroundWindow(nint window);

    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial int TrackPopupMenuEx(nint menu, int flags, int x, int y, nint owner, nint parameters);

    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DestroyMenu(nint menu);

    [StructLayout(LayoutKind.Sequential)]
    private unsafe struct NotifyIconData
    {
        public int Size;
        public nint Window;
        public int Id;
        public int Flags;
        public int CallbackMessage;
        public nint Icon;
        public fixed ushort Tip[TipLength];
        public int State;
        public int StateMask;
        public fixed ushort Info[256];
        public int Version;
        public fixed ushort InfoTitle[64];
        public int InfoFlags;
        public Guid Item;
        public nint BalloonIcon;
    }
}
