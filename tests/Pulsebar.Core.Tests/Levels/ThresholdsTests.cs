using Pulsebar.Core.Levels;
using Pulsebar.Core.Measurements;

namespace Pulsebar.Core.Tests.Levels;

public class ThresholdsTests
{
    private readonly Thresholds _thresholds = new(high: 80, critical: 95);

    [Theory]
    [InlineData(1, Level.Normal)]
    [InlineData(79, Level.Normal)]
    [InlineData(80, Level.High)]
    [InlineData(94, Level.High)]
    [InlineData(95, Level.Critical)]
    [InlineData(150, Level.Critical)]
    public void ALevelStartsWhenItsThresholdIsReached(double celsius, Level expected)
    {
        Assert.Equal(expected, _thresholds.Evaluate(Reading.FromTemperatureCelsius(celsius)));
    }

    [Theory]
    [InlineData(79.4, Level.Normal)]
    [InlineData(79.5, Level.High)]
    [InlineData(94.5, Level.Critical)]
    public void TheLevelMatchesTheDisplayedValue(double percent, Level expected)
    {
        Assert.Equal(expected, _thresholds.Evaluate(Reading.FromUsagePercent(percent)));
    }

    [Fact]
    public void AReadingWithoutValueHasNoLevel()
    {
        Assert.Null(_thresholds.Evaluate(Reading.Unavailable));
        Assert.Null(_thresholds.Evaluate(Reading.Unsupported));
    }

    [Theory]
    [InlineData(95, 95)]
    [InlineData(96, 95)]
    public void AHighThresholdNotBelowTheCriticalOneIsRejected(int high, int critical)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Thresholds(high, critical));
    }
}
