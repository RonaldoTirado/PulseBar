namespace Pulsebar.Bar.Tests;

internal sealed class FakeClock : TimeProvider
{
    private long _ticks;

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    public void Advance(TimeSpan elapsed)
    {
        _ticks += elapsed.Ticks;
    }

    public override DateTimeOffset GetUtcNow()
    {
        return DateTimeOffset.UnixEpoch.AddYears(50).AddTicks(_ticks);
    }

    public override long GetTimestamp()
    {
        return _ticks;
    }
}
