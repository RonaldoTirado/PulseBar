namespace Pulsebar.Sensors.Disks;

internal readonly record struct DiskActivitySample(long IdleTicks, long QueryTicks)
{
    private const double FullActivityPercent = 100;

    public double? GetActivityPercentSince(DiskActivitySample previous)
    {
        var elapsed = (double)QueryTicks - previous.QueryTicks;
        var idle = (double)IdleTicks - previous.IdleTicks;

        return elapsed > 0 && idle >= 0
            ? Math.Clamp(FullActivityPercent * (1 - (idle / elapsed)), 0, FullActivityPercent)
            : null;
    }
}
