using Pulsebar.Core.Settings;

namespace Pulsebar.Bar;

internal static class BarLocator
{
    private const int StandardDpi = 96;
    private const int CornerMargin = 8;

    public static (int X, int Y)? Locate(BarPlacement placement, IReadOnlyList<ConnectedMonitor> monitors, Bounds bar)
    {
        if (monitors.Count == 0)
        {
            return null;
        }

        var monitor = monitors.FirstOrDefault(monitor => monitor.Id == placement.MonitorId)
            ?? monitors.FirstOrDefault(monitor => monitor.IsPrimary)
            ?? monitors[0];

        var (x, y) = placement.Positions.TryGetValue(monitor.Id, out var position)
            ? GetSavedPoint(monitor, position)
            : GetCorner(monitor, bar);

        return KeepInside(monitor.Area, bar, x, y);
    }

    public static ChosenPlace? Describe(IReadOnlyList<ConnectedMonitor> monitors, Bounds bar)
    {
        var monitor = monitors.MinBy(monitor => GetSquaredDistance(monitor.Area, bar));

        if (monitor is null)
        {
            return null;
        }

        var (x, y) = KeepInside(monitor.Area, bar, bar.Left, bar.Top);
        var left = Scale(x - monitor.Area.Left, monitor.Dpi, StandardDpi);
        var top = Scale(y - monitor.Area.Top, monitor.Dpi, StandardDpi);

        return BarPosition.TryCreate(left, top, out var position) ? new ChosenPlace(monitor.Id, position) : null;
    }

    private static (int X, int Y) GetSavedPoint(ConnectedMonitor monitor, BarPosition position)
    {
        return (
            monitor.Area.Left + Scale(position.Left, StandardDpi, monitor.Dpi),
            monitor.Area.Top + Scale(position.Top, StandardDpi, monitor.Dpi));
    }

    private static (int X, int Y) GetCorner(ConnectedMonitor monitor, Bounds bar)
    {
        var margin = Scale(CornerMargin, StandardDpi, monitor.Dpi);

        return (monitor.FreeArea.Right - bar.Width - margin, monitor.FreeArea.Bottom - bar.Height - margin);
    }

    private static (int X, int Y) KeepInside(Bounds area, Bounds bar, int x, int y)
    {
        return (
            Math.Max(area.Left, Math.Min(x, area.Right - bar.Width)),
            Math.Max(area.Top, Math.Min(y, area.Bottom - bar.Height)));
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
