using Pulsebar.Core.Settings;

namespace Pulsebar.Bar.Tests;

public class BarLocatorTests
{
    private static readonly Bounds Bar = new(0, 0, 700, 32);

    private static readonly ConnectedMonitor Primary = new(
        "primary",
        new Bounds(0, 0, 1920, 1080),
        new Bounds(0, 0, 1920, 1020),
        Dpi: 120,
        IsPrimary: true);

    private static readonly ConnectedMonitor Left = new(
        "left",
        new Bounds(-2560, -200, 0, 1240),
        new Bounds(-2560, -200, 0, 1200),
        Dpi: 96,
        IsPrimary: false);

    [Fact]
    public void WithoutASavedPlaceItGoesToTheTopCenterOfThePrimaryMonitor()
    {
        Assert.Equal((610, 0), BarLocator.Locate(BarPlacement.Initial, [Left, Primary], Bar));
    }

    [Theory]
    [InlineData(BarAnchor.TopLeft, 100)]
    [InlineData(BarAnchor.TopCenter, 610)]
    [InlineData(BarAnchor.TopRight, 1120)]
    public void AnAnchoredBarTouchesTheTopAndLeavesTheTaskbarFree(BarAnchor anchor, int expectedX)
    {
        var monitor = Primary with { FreeArea = new Bounds(100, 60, 1820, 1080) };

        Assert.Equal((expectedX, 60), BarLocator.Locate(BarPlacement.Initial.AnchoredAt(anchor), [monitor], Bar));
    }

    [Theory]
    [InlineData(0, -58, 1920, 2, 0, 60, 1920, 1080)]
    [InlineData(0, 1078, 1920, 1138, 0, 0, 1920, 1020)]
    [InlineData(-58, 0, 2, 1080, 60, 0, 1920, 1080)]
    [InlineData(1918, 0, 1978, 1080, 0, 0, 1860, 1080)]
    [InlineData(0, 0, 0, 0, 0, 0, 1920, 1080)]
    public void AHiddenTaskbarKeepsItsSpaceOnItsOwnEdge(
        int left,
        int top,
        int right,
        int bottom,
        int freeLeft,
        int freeTop,
        int freeRight,
        int freeBottom)
    {
        var free = MonitorList.ExcludeTaskbar(Primary.Area, Primary.Area, new Bounds(left, top, right, bottom));

        Assert.Equal(new Bounds(freeLeft, freeTop, freeRight, freeBottom), free);
    }

    [Fact]
    public void AVisibleTaskbarIsNotDiscountedTwice()
    {
        var workArea = new Bounds(0, 60, 1920, 1080);

        Assert.Equal(workArea, MonitorList.ExcludeTaskbar(workArea, Primary.Area, new Bounds(0, 0, 1920, 60)));
    }

    [Fact]
    public void AnchoringKeepsTheChosenMonitor()
    {
        var placement = BarPlacement.Initial.With("left", At(100, 50)).AnchoredAt(BarAnchor.TopRight);

        Assert.Equal((-700, -200), BarLocator.Locate(placement, [Primary, Left], Bar));
        Assert.Equal((1220, 0), BarLocator.Locate(placement, [Primary], Bar));
    }

    [Fact]
    public void WithoutASavedPlaceABarWiderThanTheScreenShowsItsStart()
    {
        Assert.Equal((0, 0), BarLocator.Locate(BarPlacement.Initial, [Primary], Bar with { Right = 3000 }));
    }

    [Fact]
    public void ItGoesToTheSavedPlaceOfTheChosenMonitor()
    {
        var placement = BarPlacement.Initial.With("primary", At(8, 80)).With("left", At(100, 50));

        Assert.Equal((-2460, -150), BarLocator.Locate(placement, [Primary, Left], Bar));
    }

    [Fact]
    public void ItWaitsInThePrimaryMonitorAndReturnsWhenItsMonitorIsBack()
    {
        var placement = BarPlacement.Initial.With("primary", At(8, 80)).With("left", At(100, 50));

        Assert.Equal((10, 100), BarLocator.Locate(placement, [Primary], Bar));
        Assert.Equal((-2460, -150), BarLocator.Locate(placement, [Primary, Left], Bar));
    }

    [Fact]
    public void APlaceOutsideTheScreenBecomesVisible()
    {
        var placement = BarPlacement.Initial.With("primary", At(BarPosition.Maximum, BarPosition.Maximum));

        Assert.Equal((1220, 1048), BarLocator.Locate(placement, [Primary], Bar));
    }

    [Fact]
    public void ABarWiderThanTheScreenShowsItsStart()
    {
        var placement = BarPlacement.Initial.With("primary", At(50, 0));

        Assert.Equal((0, 0), BarLocator.Locate(placement, [Primary], Bar with { Right = 3000 }));
    }

    [Fact]
    public void WithoutMonitorsThereIsNoPlace()
    {
        Assert.Null(BarLocator.Locate(BarPlacement.Initial, [], Bar));
        Assert.Null(BarLocator.Describe([], Bar));
        Assert.Null(BarLocator.FindMonitor(BarPlacement.Initial, []));
    }

    [Fact]
    public void TheMonitorIsTheChosenOneOrThePrimaryWhileItIsDisconnected()
    {
        var placement = BarPlacement.Initial.With("left", At(100, 50));

        Assert.Same(Left, BarLocator.FindMonitor(placement, [Primary, Left]));
        Assert.Same(Primary, BarLocator.FindMonitor(placement, [Primary]));
        Assert.Same(Primary, BarLocator.FindMonitor(BarPlacement.Initial, [Left, Primary]));
    }

    [Theory]
    [InlineData(-2460, -150, "left", 100, 50)]
    [InlineData(10, 100, "primary", 8, 80)]
    [InlineData(-300, 100, "primary", 0, 80)]
    [InlineData(-400, 100, "left", 1860, 300)]
    [InlineData(5000, 5000, "primary", 976, 838)]
    public void ADroppedBarBelongsToTheMonitorUnderItsCenter(int x, int y, string monitorId, int left, int top)
    {
        var dropped = new Bounds(x, y, x + Bar.Width, y + Bar.Height);

        Assert.Equal(new ChosenPlace(monitorId, At(left, top)), BarLocator.Describe([Primary, Left], dropped));
    }

    [Theory]
    [InlineData(300, 400, 300, 400)]
    [InlineData(1500, 1070, 1220, 1048)]
    [InlineData(-300, -40, 0, 0)]
    [InlineData(-400, 100, -700, 100)]
    [InlineData(-3000, -900, -2560, -200)]
    public void ABarBeingMovedStaysWholeInTheMonitorUnderItsCenter(int x, int y, int expectedX, int expectedY)
    {
        var moved = BarLocator.KeepOnScreen([Primary, Left], new Bounds(x, y, x + Bar.Width, y + Bar.Height));

        Assert.Equal(new Bounds(expectedX, expectedY, expectedX + Bar.Width, expectedY + Bar.Height), moved);
    }

    [Theory]
    [InlineData(200, 0)]
    [InlineData(-30, -30)]
    [InlineData(-900, -80)]
    public void ABarWiderThanTheScreenCanBeMovedToSeeBothEnds(int x, int expectedX)
    {
        var moved = BarLocator.KeepOnScreen([Primary], new Bounds(x, 100, x + 2000, 132));

        Assert.Equal(new Bounds(expectedX, 100, expectedX + 2000, 132), moved);
    }

    [Fact]
    public void WithoutMonitorsTheMovementIsNotChanged()
    {
        Assert.Equal(Bar, BarLocator.KeepOnScreen([], Bar));
    }

    [Fact]
    public void ADroppedBarReturnsToTheSamePoint()
    {
        for (var x = 0; x <= Primary.Area.Right - Bar.Width; x += 7)
        {
            var place = BarLocator.Describe([Primary], new Bounds(x, 500, x + Bar.Width, 532))!;
            var located = BarLocator.Locate(BarPlacement.Initial.With(place.MonitorId, place.Position), [Primary], Bar);

            Assert.InRange(located!.Value.X, x - 1, x + 1);
        }
    }

    [Fact]
    public void WindowsReportsOnePrimaryMonitorWithItsOwnId()
    {
        var monitors = MonitorList.GetConnected();

        Assert.Single(monitors, monitor => monitor.IsPrimary);
        Assert.Equal(monitors.Count, monitors.Select(monitor => monitor.Id).Distinct().Count());
        Assert.All(monitors, monitor => Assert.False(string.IsNullOrWhiteSpace(monitor.Id)));
        Assert.All(monitors, monitor => Assert.InRange(monitor.Dpi, 96, 960));
    }

    private static BarPosition At(int left, int top)
    {
        Assert.True(BarPosition.TryCreate(left, top, out var position));

        return position;
    }
}
