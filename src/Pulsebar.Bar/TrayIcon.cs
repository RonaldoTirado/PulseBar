using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows.Threading;
using Pulsebar.Events;

namespace Pulsebar.Bar;

internal sealed partial class TrayIcon : IDisposable
{
    private const int IconId = 1;
    private const nint ApplicationIconResource = 32512;
    private const int CallbackMessage = 0x8001;
    private const int CloseMessage = 0x10;
    private const int ContextMenuEvent = 0x7B;
    private const int SelectEvent = 0x400;
    private const int KeyboardSelectEvent = 0x401;

    private static readonly TimeSpan RetryInterval = TimeSpan.FromSeconds(5);

    private static readonly string Tooltip = $"PulseBar {AppVersion.Current.Number}";

    private readonly HwndSource _window;
    private readonly nint _icon;
    private readonly int _taskbarCreatedMessage;
    private readonly Func<IReadOnlyList<BarCommand>> _getCommands;
    private readonly Func<BarCommand, string> _getText;
    private readonly Func<BarCommand, bool> _isChecked;
    private readonly Action<BarCommand> _execute;
    private readonly Action _taskbarCreated;
    private readonly EventReporter _events;
    private readonly DispatcherTimer _retry;

    public TrayIcon(
        Func<IReadOnlyList<BarCommand>> getCommands,
        Func<BarCommand, string> getText,
        Func<BarCommand, bool> isChecked,
        Action<BarCommand> execute,
        Action taskbarCreated,
        EventReporter events)
    {
        _events = events;
        _getCommands = getCommands;
        _getText = getText;
        _isChecked = isChecked;
        _execute = execute;
        _taskbarCreated = taskbarCreated;
        _taskbarCreatedMessage = RegisterWindowMessageW("TaskbarCreated");
        _icon = LoadApplicationIcon();
        _window = new HwndSource(new HwndSourceParameters("pulsebar-tray") { WindowStyle = 0 });
        _window.AddHook(HandleMessage);
        _retry = new DispatcherTimer { Interval = RetryInterval };
        _retry.Tick += (_, _) => Add();
        Add();
    }

    public void Dispose()
    {
        _retry.Stop();
        var data = CreateData();
        Shell_NotifyIconW(NotifyDelete, ref data);
        _window.Dispose();
        DestroyIcon(_icon);
    }

    private static nint LoadApplicationIcon()
    {
        var size = GetSystemMetricsForDpi(SmallIconWidth, GetDpiForSystem());
        var icon = LoadImageW(GetModuleHandleW(null), ApplicationIconResource, IconImage, size, size, 0);

        return icon != 0 ? icon : throw new Win32Exception();
    }

    private void Add()
    {
        var data = CreateData();
        var isAdded = Shell_NotifyIconW(NotifyAdd, ref data) || Shell_NotifyIconW(NotifyModify, ref data);

        if (isAdded)
        {
            Shell_NotifyIconW(NotifySetVersion, ref data);
            _retry.Stop();
        }
        else
        {
            _events.ReportMissingIcon();
            _retry.Start();
        }
    }

    private nint HandleMessage(nint window, int message, nint wParam, nint lParam, ref bool handled)
    {
        if (message == _taskbarCreatedMessage)
        {
            Add();
            _taskbarCreated();
        }
        else if (message == CloseMessage)
        {
            handled = true;
            _execute(BarCommand.Exit);
        }
        else if (message == CallbackMessage && IsMenuRequest((int)(lParam & 0xFFFF)))
        {
            handled = true;
            ShowMenu(x: (short)(wParam & 0xFFFF), y: (short)((wParam >> 16) & 0xFFFF));
        }

        return 0;
    }

    private static bool IsMenuRequest(int notification)
    {
        return notification is ContextMenuEvent or SelectEvent or KeyboardSelectEvent;
    }

    private void ShowMenu(int x, int y)
    {
        var menu = CreatePopupMenu();

        try
        {
            AddCommands(menu, _getCommands());

            SetForegroundWindow(_window.Handle);
            var chosen = TrackPopupMenuEx(menu, MenuReturnsCommand | MenuAboveCursor, x, y, _window.Handle, 0);

            if (chosen != 0)
            {
                _execute((BarCommand)chosen);
            }
        }
        finally
        {
            DestroyMenu(menu);
        }
    }

    private void AddCommands(nint menu, IReadOnlyList<BarCommand> commands)
    {
        foreach (var command in commands)
        {
            var text = _getText(command);

            if (BarMenu.GetSubmenu(command) is { Count: > 0 } children)
            {
                var submenu = CreatePopupMenu();
                AddCommands(submenu, children);
                AppendMenuW(menu, MenuItemOpensSubmenu, submenu, text);
            }
            else
            {
                AppendMenuW(menu, _isChecked(command) ? MenuItemChecked : 0, (nint)command, text);
            }
        }
    }

    private unsafe NotifyIconData CreateData()
    {
        var data = new NotifyIconData
        {
            Size = sizeof(NotifyIconData),
            Window = _window.Handle,
            Id = IconId,
            Flags = HasMessage | HasIcon | HasTooltip | ShowsTooltip,
            CallbackMessage = CallbackMessage,
            Icon = _icon,
            Version = NotifyVersion,
        };
        MemoryMarshal.Cast<char, ushort>(Tooltip.AsSpan()).CopyTo(new Span<ushort>(data.Tip, TipLength));

        return data;
    }
}
