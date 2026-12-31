using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows.Threading;
using Pulsebar.Core.Centering;
using Pulsebar.Events;

namespace Pulsebar.Bar;

internal sealed partial class ShiftGesture : ICentering, IDisposable
{
    private const int InputMessage = 0xFF;
    private const int ReadData = 0x10000003;
    private const int HeaderSize = 24;
    private const ushort DesktopPage = 1;
    private const ushort MouseUsage = 2;
    private const ushort KeyboardUsage = 6;
    private const int ReceiveInBackground = 0x100;
    private const int StopReceiving = 1;
    private const int ControlKey = 0x11;
    private const int AltKey = 0x12;
    private const int LeftWindowsKey = 0x5B;
    private const int RightWindowsKey = 0x5C;

    private static readonly nint MessageOnly = -3;

    private readonly Action _completed;
    private readonly EventReporter _events;
    private readonly ShiftTaps _taps;
    private readonly HwndSource _window;
    private readonly DispatcherTimer _mouseLimit;
    private bool _isEnabled;
    private bool _isWatchingMouse;

    public ShiftGesture(Action completed, EventReporter events, TimeProvider clock)
    {
        _completed = completed;
        _events = events;
        _taps = new ShiftTaps(clock);
        _window = new HwndSource(new HwndSourceParameters("pulsebar-shift")
        {
            ParentWindow = MessageOnly,
            WindowStyle = 0,
        });
        _window.AddHook(HandleMessage);
        _mouseLimit = new DispatcherTimer { Interval = ShiftTaps.Limit };
        _mouseLimit.Tick += (_, _) => StopWatchingMouse();
    }

    public void SetEnabled(bool isEnabled)
    {
        if (isEnabled == _isEnabled)
        {
            return;
        }

        if (!TryRegister(KeyboardUsage, isEnabled))
        {
            _events.ReportFailedKeyboard(new Win32Exception());
            return;
        }

        _isEnabled = isEnabled;
        _taps.Reset();
        StopWatchingMouse();
    }

    public void Dispose()
    {
        SetEnabled(false);
        _window.Dispose();
    }

    internal void Handle(KeyInput input)
    {
        if (!_isEnabled)
        {
            return;
        }

        var isCompleted = _taps.Complete(input);

        if (input == KeyInput.ShiftDown)
        {
            WatchMouse();
        }
        else if (isCompleted || input == KeyInput.Other)
        {
            StopWatchingMouse();
        }

        if (isCompleted)
        {
            _completed();
        }
    }

    private static bool IsHeld(int key)
    {
        return (GetAsyncKeyState(key) & 0x8000) != 0;
    }

    private static bool IsShortcut()
    {
        return IsHeld(ControlKey) || IsHeld(AltKey) || IsHeld(LeftWindowsKey) || IsHeld(RightWindowsKey);
    }

    private nint HandleMessage(nint window, int message, nint wParam, nint lParam, ref bool handled)
    {
        if (message == InputMessage && ReadInput(lParam) is { } input)
        {
            Handle(input != KeyInput.Other && IsShortcut() ? KeyInput.Other : input);
        }

        return 0;
    }

    private static unsafe KeyInput? ReadInput(nint handle)
    {
        var size = sizeof(RawInput);

        return GetRawInputData(handle, ReadData, out var input, ref size, HeaderSize) > 0 ? input.Read() : null;
    }

    private void WatchMouse()
    {
        _isWatchingMouse = _isWatchingMouse || TryRegister(MouseUsage, isWanted: true);
        _mouseLimit.Stop();
        _mouseLimit.Start();
    }

    private void StopWatchingMouse()
    {
        _mouseLimit.Stop();

        if (_isWatchingMouse)
        {
            _isWatchingMouse = !TryRegister(MouseUsage, isWanted: false);
        }
    }

    private unsafe bool TryRegister(ushort usage, bool isWanted)
    {
        var device = new InputDevice
        {
            Page = DesktopPage,
            Usage = usage,
            Flags = isWanted ? ReceiveInBackground : StopReceiving,
            Window = isWanted ? _window.Handle : 0,
        };

        return RegisterRawInputDevices(device, 1, sizeof(InputDevice));
    }

    [LibraryImport("user32.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool RegisterRawInputDevices(in InputDevice devices, int count, int size);

    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial int GetRawInputData(nint handle, int command, out RawInput data, ref int size, int headerSize);

    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial short GetAsyncKeyState(int key);

    [StructLayout(LayoutKind.Sequential)]
    private struct InputDevice
    {
        public ushort Page;
        public ushort Usage;
        public int Flags;
        public nint Window;
    }
}
