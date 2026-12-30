using System.Runtime.InteropServices;

namespace Pulsebar.Bar;

internal sealed partial class TopEdgeReservation : ISpaceReservation
{
    private const int NotificationMessage = 0x8002;
    private const int PositionChanged = 1;
    private const int TopEdge = 1;
    private const int Register = 0;
    private const int Unregister = 1;
    private const int QueryPosition = 2;
    private const int SetPosition = 3;

    private static readonly int TaskbarCreatedMessage = RegisterWindowMessageW("TaskbarCreated");

    private nint _window;
    private Bounds _requested;
    private Bounds? _reserved;
    private bool _mustRecheck;

    public static bool IsEdgeChange(int message, nint wParam)
    {
        return message == NotificationMessage && wParam == PositionChanged;
    }

    public static bool IsTaskbarRestart(int message)
    {
        return message == TaskbarCreatedMessage;
    }

    public Bounds Reserve(nint window, Bounds requested)
    {
        if (_reserved is { } current && requested == _requested && !_mustRecheck)
        {
            return current;
        }

        if (_window == 0)
        {
            var registration = CreateData(window);

            if (SHAppBarMessage(Register, ref registration) == 0)
            {
                return requested;
            }

            _window = window;
        }

        _requested = requested;
        _mustRecheck = false;
        var available = Send(QueryPosition, requested);

        if (_reserved != available)
        {
            _reserved = Send(SetPosition, available);
        }

        return _reserved.Value;
    }

    public void Recheck()
    {
        _mustRecheck = true;
    }

    public void Release()
    {
        if (_window == 0)
        {
            return;
        }

        var data = CreateData(_window);
        SHAppBarMessage(Unregister, ref data);
        _window = 0;
        _reserved = null;
    }

    private static unsafe AppBarData CreateData(nint window)
    {
        return new AppBarData
        {
            Size = sizeof(AppBarData),
            Window = window,
            CallbackMessage = NotificationMessage,
            Edge = TopEdge,
        };
    }

    private Bounds Send(int message, Bounds requested)
    {
        var data = CreateData(_window);
        data.Area = requested;
        SHAppBarMessage(message, ref data);

        return data.Area with { Bottom = data.Area.Top + requested.Height };
    }

    [LibraryImport("shell32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial nint SHAppBarMessage(int message, ref AppBarData data);

    [LibraryImport("user32.dll", StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial int RegisterWindowMessageW(string name);

    [StructLayout(LayoutKind.Sequential)]
    private struct AppBarData
    {
        public int Size;
        public nint Window;
        public int CallbackMessage;
        public int Edge;
        public Bounds Area;
        public nint Parameter;
    }
}
