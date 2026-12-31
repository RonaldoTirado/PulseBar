using System.Runtime.InteropServices;
using Pulsebar.Core.Centering;

namespace Pulsebar.Bar;

internal static partial class ActiveWindow
{
    private const int Style = -16;
    private const int ExtendedStyle = -20;
    private const nint Caption = 0xC00000;
    private const nint ToolWindow = 0x80;
    private const nint NoActivate = 0x08000000;
    private const int VisibleFrame = 9;
    private const int ClassNameLength = 256;
    private const uint KeepSizeOrderAndFocus = 0x1 | 0x4 | 0x10;
    private const uint WithoutWaiting = 0x4000;

    private static readonly HashSet<string> WindowsShell = new(StringComparer.Ordinal)
    {
        "Progman",
        "WorkerW",
        "Shell_TrayWnd",
        "Shell_SecondaryTrayWnd",
        "Windows.UI.Core.CoreWindow",
        "XamlExplorerHostIslandWindow",
        "TopLevelWindowForOverflowXamlIsland",
        "ControlCenterWindow",
    };

    public static void Center()
    {
        TryCenter(GetForegroundWindow());
    }

    internal static bool TryCenter(nint window)
    {
        return CanMove(window)
            && GetWindowRect(window, out var bounds)
            && MonitorList.FindFor(window) is { } monitor
            && !Covers(bounds, monitor.Area)
            && MoveToCenter(window, bounds, monitor.FreeArea);
    }

    internal static bool Covers(Bounds window, Bounds area)
    {
        return window.Left <= area.Left
            && window.Top <= area.Top
            && window.Right >= area.Right
            && window.Bottom >= area.Bottom;
    }

    internal static ScreenPoint FindCenteredCorner(Bounds window, Bounds frame, Bounds area)
    {
        return new ScreenPoint(
            CenteredSpan.GetStart(area.Left, area.Width, frame.Width) - (frame.Left - window.Left),
            CenteredSpan.GetStart(area.Top, area.Height, frame.Height) - (frame.Top - window.Top));
    }

    internal static bool IsPanel(nint style, nint extendedStyle)
    {
        var isUntitledTool = (extendedStyle & ToolWindow) != 0 && (style & Caption) != Caption;

        return isUntitledTool || (extendedStyle & NoActivate) != 0;
    }

    private static bool CanMove(nint window)
    {
        return window != 0
            && IsWindowVisible(window)
            && !IsIconic(window)
            && !IsZoomed(window)
            && !IsPanel(GetWindowLongPtrW(window, Style), GetWindowLongPtrW(window, ExtendedStyle))
            && !WindowsShell.Contains(GetClassName(window));
    }

    private static bool MoveToCenter(nint window, Bounds bounds, Bounds area)
    {
        var hasFrame = DwmGetWindowAttribute(window, VisibleFrame, out var frame, Marshal.SizeOf<Bounds>()) == 0;
        var corner = FindCenteredCorner(bounds, hasFrame ? frame : bounds, area);

        return SetWindowPos(window, 0, corner.X, corner.Y, 0, 0, KeepSizeOrderAndFocus | WithoutWaiting);
    }

    private static unsafe string GetClassName(nint window)
    {
        var name = stackalloc char[ClassNameLength];

        return new string(name, 0, GetClassNameW(window, name, ClassNameLength));
    }

    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial nint GetForegroundWindow();

    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool IsWindowVisible(nint window);

    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool IsIconic(nint window);

    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool IsZoomed(nint window);

    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial nint GetWindowLongPtrW(nint window, int index);

    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static unsafe partial int GetClassNameW(nint window, char* name, int capacity);

    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetWindowRect(nint window, out Bounds bounds);

    [LibraryImport("dwmapi.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial int DwmGetWindowAttribute(nint window, int attribute, out Bounds value, int size);

    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetWindowPos(nint window, nint after, int x, int y, int width, int height, uint flags);
}
