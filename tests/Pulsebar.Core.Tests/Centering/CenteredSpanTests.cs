using Pulsebar.Core.Centering;

namespace Pulsebar.Core.Tests.Centering;

public class CenteredSpanTests
{
    [Theory]
    [InlineData(0, 1920, 800, 560)]
    [InlineData(40, 1000, 500, 290)]
    [InlineData(-1920, 1920, 800, -1360)]
    [InlineData(0, 1000, 999, 0)]
    [InlineData(40, 1000, 1000, 40)]
    [InlineData(40, 1000, 1600, 40)]
    public void TheSpaceIsSharedAndWhatDoesNotFitStartsAtTheEdge(int areaStart, int areaLength, int length, int expected)
    {
        Assert.Equal(expected, CenteredSpan.GetStart(areaStart, areaLength, length));
    }
}
