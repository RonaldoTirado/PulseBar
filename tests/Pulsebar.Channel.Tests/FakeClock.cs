namespace Pulsebar.Channel.Tests;

internal sealed class FakeClock : TimeProvider
{
    private long _ticks;

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    public void Advance(TimeSpan elapsed)
    {
        _ticks += elapsed.Ticks;
    }

    public override long GetTimestamp()
    {
        return _ticks;
    }
}
