namespace Pulsebar.Channel.Tests;

public class RecentTemperaturesTests
{
    [Fact]
    public void TheSensorsAreReadAtMostOncePerSecond()
    {
        var source = new FakeTemperatures();
        var clock = new FakeClock();
        var recent = new RecentTemperatures(source, clock);

        recent.Read();
        clock.Advance(TimeSpan.FromMilliseconds(999));
        recent.Read();
        Assert.Equal(1, source.ReadCount);

        clock.Advance(TimeSpan.FromMilliseconds(1));
        recent.Read();
        Assert.Equal(2, source.ReadCount);
    }
}
