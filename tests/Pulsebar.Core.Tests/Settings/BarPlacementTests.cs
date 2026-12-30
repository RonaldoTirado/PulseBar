using Pulsebar.Core.Settings;

namespace Pulsebar.Core.Tests.Settings;

public class BarPlacementTests
{
    [Fact]
    public void TheInitialPlaceIsTheTopCenter()
    {
        Assert.Equal(BarAnchor.TopCenter, BarPlacement.Initial.ChosenAnchor);
    }

    [Fact]
    public void AnchoringForgetsThePlacesSetByHandAndKeepsTheMonitor()
    {
        var byHand = BarPlacement.Initial.With("a", At(1, 2)).With("b", At(3, 4));
        Assert.Null(byHand.ChosenAnchor);

        var anchored = byHand.AnchoredAt(BarAnchor.TopRight);

        Assert.Equal(BarAnchor.TopRight, anchored.ChosenAnchor);
        Assert.Equal("b", anchored.MonitorId);
        Assert.Empty(anchored.Positions);
    }

    [Theory]
    [InlineData((BarAnchor)9, "a", "a")]
    [InlineData(BarAnchor.TopLeft, " ", null)]
    [InlineData(BarAnchor.TopLeft, null, "a")]
    [InlineData(BarAnchor.TopLeft, "b", "a")]
    [InlineData(BarAnchor.TopLeft, " ", " ")]
    public void AnInconsistentPlaceIsRejected(BarAnchor anchor, string? monitorId, string? positionedMonitorId)
    {
        var positions = new Dictionary<string, BarPosition>();

        if (positionedMonitorId is not null)
        {
            positions[positionedMonitorId] = At(1, 2);
        }

        Assert.False(BarPlacement.TryCreate(anchor, monitorId, positions, out var placement));
        Assert.Null(placement);
    }

    private static BarPosition At(int left, int top)
    {
        Assert.True(BarPosition.TryCreate(left, top, out var position));

        return position;
    }
}
