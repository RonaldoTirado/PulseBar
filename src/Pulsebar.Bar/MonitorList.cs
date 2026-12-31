using System.Runtime.InteropServices;

namespace Pulsebar.Bar;

internal static partial class MonitorList
{
    private const int NameLength = 32;
    private const int TextLength = 128;
    private const int PrimaryFlag = 1;
    private const int InterfaceName = 1;
    private const int EffectiveDpi = 0;
    private const int StandardDpi = 96;
    private const int NearestMonitor = 2;

    public static unsafe IReadOnlyList<ConnectedMonitor> GetConnected()
    {
        var handles = new List<nint>();
        var reference = GCHandle.Alloc(handles);

        try
        {
            EnumDisplayMonitors(0, 0, &Collect, GCHandle.ToIntPtr(reference));
        }
        finally
        {
            reference.Free();
        }

        return [.. handles.Select(Describe).OfType<ConnectedMonitor>()];
    }

    public static ConnectedMonitor? FindFor(nint window)
    {
        return Describe(MonitorFromWindow(window, NearestMonitor));
    }

    internal static Bounds ExcludeTaskbar(Bounds workArea, Bounds area, Bounds taskbar)
    {
        if (taskbar.Width > taskbar.Height)
        {
            return taskbar.Top + taskbar.Bottom < area.Top + area.Bottom
                ? workArea with { Top = Math.Max(workArea.Top, area.Top + taskbar.Height) }
                : workArea with { Bottom = Math.Min(workArea.Bottom, area.Bottom - taskbar.Height) };
        }

        return taskbar.Left + taskbar.Right < area.Left + area.Right
            ? workArea with { Left = Math.Max(workArea.Left, area.Left + taskbar.Width) }
            : workArea with { Right = Math.Min(workArea.Right, area.Right - taskbar.Width) };
    }

    [UnmanagedCallersOnly]
    private static int Collect(nint monitor, nint deviceContext, nint area, nint list)
    {
        ((List<nint>)GCHandle.FromIntPtr(list).Target!).Add(monitor);

        return 1;
    }

    private static unsafe ConnectedMonitor? Describe(nint handle)
    {
        var information = new MonitorInfo { Size = sizeof(MonitorInfo) };

        if (!GetMonitorInfoW(handle, ref information))
        {
            return null;
        }

        var isPrimary = (information.Flags & PrimaryFlag) != 0;
        var dpi = GetDpiForMonitor(handle, EffectiveDpi, out var horizontal, out _) == 0 ? horizontal : StandardDpi;

        return new ConnectedMonitor(
            GetId(information.Device),
            information.Area,
            isPrimary ? WithoutTaskbar(information) : information.WorkArea,
            dpi,
            isPrimary);
    }

    private static unsafe string GetId(char* adapter)
    {
        var device = new DisplayDevice { Size = sizeof(DisplayDevice) };
        var hasId = EnumDisplayDevicesW(adapter, 0, ref device, InterfaceName) && device.Id[0] != '\0';

        return hasId ? ReadText(device.Id, TextLength) : ReadText(adapter, NameLength);
    }

    private static unsafe string ReadText(char* text, int capacity)
    {
        var characters = new ReadOnlySpan<char>(text, capacity);
        var end = characters.IndexOf('\0');

        return new string(end < 0 ? characters : characters[..end]);
    }

    private static Bounds WithoutTaskbar(in MonitorInfo monitor)
    {
        var taskbar = FindWindowW("Shell_TrayWnd", null);

        return taskbar != 0 && GetWindowRect(taskbar, out var bounds)
            ? ExcludeTaskbar(monitor.WorkArea, monitor.Area, bounds)
            : monitor.WorkArea;
    }

    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static unsafe partial bool EnumDisplayMonitors(
        nint deviceContext,
        nint clip,
        delegate* unmanaged<nint, nint, nint, nint, int> callback,
        nint data);

    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetMonitorInfoW(nint monitor, ref MonitorInfo information);

    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static unsafe partial bool EnumDisplayDevicesW(char* adapter, int index, ref DisplayDevice device, int flags);

    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial nint MonitorFromWindow(nint window, int fallback);

    [LibraryImport("shcore.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial int GetDpiForMonitor(nint monitor, int kind, out int horizontal, out int vertical);

    [LibraryImport("user32.dll", StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial nint FindWindowW(string className, string? title);

    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetWindowRect(nint window, out Bounds bounds);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private unsafe struct MonitorInfo
    {
        public int Size;
        public Bounds Area;
        public Bounds WorkArea;
        public int Flags;
        public fixed char Device[NameLength];
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private unsafe struct DisplayDevice
    {
        public int Size;
        public fixed char Name[NameLength];
        public fixed char Description[TextLength];
        public int Flags;
        public fixed char Id[TextLength];
        public fixed char Key[TextLength];
    }
}
