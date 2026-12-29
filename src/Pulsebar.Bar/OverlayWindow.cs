using System.ComponentModel;
using System.Runtime.InteropServices;

namespace Pulsebar.Bar;

internal static partial class OverlayWindow
{
    private const int ExtendedStyle = -20;
    private const nint Transparent = 0x20;
    private const nint ToolWindow = 0x80;
    private const nint NoActivate = 0x08000000;
    private const nint Topmost = -1;
    private const uint KeepSizeAndFocus = 0x1 | 0x10;
    private const uint KeepPosition = 0x2;
    private const uint KeepOrder = 0x4;
    private const int AnyMenuOpen = 0x4 | 0x8 | 0x10;
    private const int ForegroundThread = 0;
    private const uint PrimaryMonitor = 1;
    private const int StandardDpi = 96;
    private const int CornerMargin = 8;

    public static void SetClicksThrough(nint window, bool isEnabled)
    {
        Marshal.SetLastPInvokeError(0);
        var style = GetWindowLongPtrW(window, ExtendedStyle) | ToolWindow | NoActivate;
        style = isEnabled ? style | Transparent : style & ~Transparent;
        var previous = SetWindowLongPtrW(window, ExtendedStyle, style);

        if (previous == 0 && Marshal.GetLastPInvokeError() != 0)
        {
            throw new Win32Exception();
        }
    }

    public static bool HasClicksThrough(nint window)
    {
        return (GetWindowLongPtrW(window, ExtendedStyle) & Transparent) != 0;
    }

    public static void KeepOnTop(nint window)
    {
        SetWindowPos(window, Topmost, 0, 0, 0, 0, KeepSizeAndFocus | KeepPosition | GetOrderFlag());
    }

    public static void KeepOnTopInCorner(nint window)
    {
        var monitor = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };

        if (!GetMonitorInfoW(MonitorFromWindow(0, PrimaryMonitor), ref monitor) || !GetWindowRect(window, out var bounds))
        {
            return;
        }

        var margin = CornerMargin * GetDpiForWindow(window) / StandardDpi;
        var x = monitor.WorkArea.Right - (bounds.Right - bounds.Left) - margin;
        var y = monitor.WorkArea.Bottom - (bounds.Bottom - bounds.Top) - margin;

        SetWindowPos(window, Topmost, x, y, 0, 0, KeepSizeAndFocus | GetOrderFlag());
    }

    private static uint GetOrderFlag()
    {
        var thread = new ThreadWindows { Size = Marshal.SizeOf<ThreadWindows>() };
        var isMenuOpen = GetGUIThreadInfo(ForegroundThread, ref thread) && (thread.Flags & AnyMenuOpen) != 0;

        return isMenuOpen ? KeepOrder : 0;
    }

    [LibraryImport("user32.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial nint GetWindowLongPtrW(nint window, int index);

    [LibraryImport("user32.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial nint SetWindowLongPtrW(nint window, int index, nint value);

    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetWindowPos(nint window, nint after, int x, int y, int width, int height, uint flags);

    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial nint MonitorFromWindow(nint window, uint fallback);

    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetMonitorInfoW(nint monitor, ref MonitorInfo information);

    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetWindowRect(nint window, out Bounds bounds);

    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial int GetDpiForWindow(nint window);

    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetGUIThreadInfo(int thread, ref ThreadWindows information);

    [StructLayout(LayoutKind.Sequential)]
    private struct ThreadWindows
    {
        public int Size;
        public int Flags;
        public nint Active;
        public nint Focus;
        public nint Capture;
        public nint MenuOwner;
        public nint MoveSize;
        public nint Caret;
        public Bounds CaretArea;
    }

    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct Bounds(int Left, int Top, int Right, int Bottom);

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo
    {
        public int Size;
        public Bounds MonitorArea;
        public Bounds WorkArea;
        public uint Flags;
    }
}
