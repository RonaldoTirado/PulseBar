using Pulsebar.Core.Measurements;

namespace Pulsebar.Core.Tests.Measurements;

public class ReadingTests
{
    [Theory]
    [InlineData(0, 0)]
    [InlineData(-0.4, 0)]
    [InlineData(79.4, 79)]
    [InlineData(79.5, 80)]
    [InlineData(100, 100)]
    [InlineData(100.4, 100)]
    public void UsageInsideTheRangeIsRoundedToTheDisplayedValue(double percent, int expected)
    {
        var reading = Reading.FromUsagePercent(percent);

        Assert.Equal(ReadingStatus.Available, reading.Status);
        Assert.Equal(expected, reading.Value);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(44.5, 45)]
    [InlineData(150, 150)]
    public void TemperatureInsideTheRangeIsRoundedToTheDisplayedValue(double celsius, int expected)
    {
        var reading = Reading.FromTemperatureCelsius(celsius);

        Assert.Equal(ReadingStatus.Available, reading.Status);
        Assert.Equal(expected, reading.Value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(-1.0)]
    [InlineData(101.0)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    [InlineData(double.MaxValue)]
    public void MissingOrImpossibleUsageIsUnavailable(double? percent)
    {
        Assert.Equal(Reading.Unavailable, Reading.FromUsagePercent(percent));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0.0)]
    [InlineData(-40.0)]
    [InlineData(151.0)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void MissingOrImpossibleTemperatureIsUnavailable(double? celsius)
    {
        Assert.Equal(Reading.Unavailable, Reading.FromTemperatureCelsius(celsius));
    }

    [Fact]
    public void AnUninitializedReadingIsUnavailable()
    {
        Assert.Equal(Reading.Unavailable, default);
        Assert.Equal(ReadingStatus.Unavailable, Reading.Unavailable.Status);
        Assert.Null(Reading.Unavailable.Value);
    }

    [Fact]
    public void AnUnsupportedReadingHasNoValueAndDiffersFromAnUnavailableOne()
    {
        Assert.Equal(ReadingStatus.Unsupported, Reading.Unsupported.Status);
        Assert.Null(Reading.Unsupported.Value);
        Assert.NotEqual(Reading.Unavailable, Reading.Unsupported);
    }
}
