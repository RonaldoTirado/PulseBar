using System.Globalization;

namespace Pulsebar.Bar.Tests;

public class WindowsClockTests
{
    [Theory]
    [InlineData("H:mm", "jue 31 dic  0:30")]
    [InlineData("HH:mm", "jue 31 dic  00:30")]
    [InlineData("h:mm", "jue 31 dic  12:30")]
    [InlineData(null, "jue 31 dic  00:30")]
    public void TheDateIsShortInSpanishAndTheTimeFollowsThePattern(string? pattern, string expected)
    {
        Assert.Equal(expected, WindowsClock.Format(new SystemTime(2026, 12, 4, 31, 0, 30, 59, 0), pattern));
    }

    [Fact]
    public void NoMonthOrDayKeepsItsPeriod()
    {
        Assert.All(
            Enumerable.Range(0, 365).Select(day => new DateTime(2026, 1, 1).AddDays(day)),
            day => Assert.DoesNotContain(
                '.',
                WindowsClock.Format(
                    new SystemTime((ushort)day.Year, (ushort)day.Month, 0, (ushort)day.Day, 8, 5, 0, 0),
                    "HH:mm")));
    }

    [Fact]
    public void TheCurrentTimeUsesTheShortPatternOfWindows()
    {
        string expected;
        string actual;

        do
        {
            expected = DateTime.Now.ToString("t", CultureInfo.CurrentCulture);
            actual = WindowsClock.Read();
        }
        while (expected != DateTime.Now.ToString("t", CultureInfo.CurrentCulture));

        Assert.EndsWith($"  {expected}", actual, StringComparison.Ordinal);
    }
}
