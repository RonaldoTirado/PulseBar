using Pulsebar.Core.Settings;

namespace Pulsebar.Bar;

internal static class BarLocator
{
    private const int StandardDpi = 96;

    public static (int X, int Y)? Locate(BarPlacement placement, IReadOnlyList<ConnectedMonitor> monitors, Bounds bar)
    {
        if (FindMonitor(placement, monitors) is not { } monitor)
        {
            return null;
        }

        var (x, y) = placement.Positions.TryGetValue(monitor.Id, out var position)
            ? GetSavedPoint(monitor, position)
            : GetAnchoredPoint(monitor, bar, placement.Anchor);

        return KeepInside(monitor.Area, bar, x, y);
    }

    public static ConnectedMonitor? FindMonitor(BarPlacement placement, IReadOnlyList<ConnectedMonitor> monitors)
    {
        return monitors.FirstOrDefault(monitor => monitor.Id == placement.MonitorId)
            ?? monitors.FirstOrDefault(monitor => monitor.IsPrimary)
            ?? (monitors.Count > 0 ? monitors[0] : null);
    }

    public static Bounds KeepOnScreen(IReadOnlyList<ConnectedMonitor> monitors, Bounds bar)
    {
        if (FindClosest(monitors, bar) is not { } monitor)
        {
            return bar;
        }

        var x = KeepReachable(bar.Left, monitor.Area.Left, monitor.Area.Right - bar.Width);
        var y = KeepReachable(bar.Top, monitor.Area.Top, monitor.Area.Bottom - bar.Height);

        return new Bounds(x, y, x + bar.Width, y + bar.Height);
    }

    public static ChosenPlace? Describe(IReadOnlyList<ConnectedMonitor> monitors, Bounds bar)
    {
        if (FindClosest(monitors, bar) is not { } monitor)
        {
            return null;
        }

        var (x, y) = KeepInside(monitor.Area, bar, bar.Left, bar.Top);
        var left = Scale(x - monitor.Area.Left, monitor.Dpi, StandardDpi);
        var top = Scale(y - monitor.Area.Top, monitor.Dpi, StandardDpi);

        return BarPosition.TryCreate(left, top, out var position) ? new ChosenPlace(monitor.Id, position) : null;
    }

    private static ConnectedMonitor? FindClosest(IReadOnlyList<ConnectedMonitor> monitors, Bounds bar)
    {
        return monitors.MinBy(monitor => GetSquaredDistance(monitor.Area, bar));
    }

    private static (int X, int Y) GetSavedPoint(ConnectedMonitor monitor, BarPosition position)
    {
        return (
            monitor.Area.Left + Scale(position.Left, StandardDpi, monitor.Dpi),
            monitor.Area.Top + Scale(position.Top, StandardDpi, monitor.Dpi));
    }

    private static (int X, int Y) GetAnchoredPoint(ConnectedMonitor monitor, Bounds bar, BarAnchor anchor)
    {
        var area = monitor.FreeArea;
        var x = anchor switch
        {
            BarAnchor.TopLeft => area.Left,
            BarAnchor.TopRight => area.Right - bar.Width,
            _ => area.Left + ((area.Width - bar.Width) / 2),
        };

        return (x, area.Top);
    }

    private static (int X, int Y) KeepInside(Bounds area, Bounds bar, int x, int y)
    {
        return (
            Math.Max(area.Left, Math.Min(x, area.Right - bar.Width)),
            Math.Max(area.Top, Math.Min(y, area.Bottom - bar.Height)));
    }

    private static int KeepReachable(int value, int start, int end)
    {
        return Math.Clamp(value, Math.Min(start, end), Math.Max(start, end));
    }

    private static long GetSquaredDistance(Bounds area, Bounds bar)
    {
        var x = bar.Left + (bar.Width / 2);
        var y = bar.Top + (bar.Height / 2);
        long horizontal = x - Math.Clamp(x, area.Left, area.Right - 1);
        long vertical = y - Math.Clamp(y, area.Top, area.Bottom - 1);

        return (horizontal * horizontal) + (vertical * vertical);
    }

    private static int Scale(int value, int fromDpi, int toDpi)
    {
        return (int)Math.Round((double)value * toDpi / fromDpi, MidpointRounding.AwayFromZero);
    }
}
