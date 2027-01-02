using Pulsebar.Core.Settings;
using Pulsebar.Events;

namespace Pulsebar.Bar.Tests;

public class TaskbarKeeperTests
{
    private const TaskbarBackground Normal = TaskbarBackground.Normal;
    private const TaskbarBackground Transparent = TaskbarBackground.Transparent;
    private const TaskbarBackground Black = TaskbarBackground.Black;

    private static readonly TimeSpan Second = TimeSpan.FromSeconds(1);

    private readonly FakeExplorer _explorer = new();
    private readonly FakeEventWriter _writer = new();
    private readonly FakeClock _clock = new();
    private readonly TaskbarKeeper _keeper;
    private readonly List<TaskbarBackground> _shown = [];
    private int _waits;
    private int _surrenders;

    public TaskbarKeeperTests()
    {
        _keeper = new TaskbarKeeper(
            _explorer,
            new EventReporter(_writer, _clock),
            _clock,
            _ =>
            {
                _waits++;
                return Task.CompletedTask;
            },
            () => _surrenders++,
            _shown.Add);
    }

    [Fact]
    public async Task ExplorerIsNeverTouchedWhileTheBackgroundIsNormal()
    {
        _keeper.SetBackground(Normal);
        _keeper.Recheck();
        _explorer.Process = 2;
        _keeper.Recheck();
        await _keeper.Work;

        Assert.Empty(_explorer.Requests);
        Assert.Empty(_writer.Ids);
    }

    [Fact]
    public async Task TheNormalBackgroundGoesBetweenTwoOthers()
    {
        await SetAsync(Black);
        await SetAsync(Transparent);
        await SetAsync(Normal);
        await SetAsync(Black);

        Assert.Equal([Black, Normal, Transparent, Normal, Black], GetRequested());
        Assert.Equal(0, _waits);
    }

    [Fact]
    public async Task TheSameBackgroundIsAppliedOnlyOnce()
    {
        await SetAsync(Black);
        await SetAsync(Black);
        await RecheckAsync();

        Assert.Equal([Black], GetRequested());
    }

    [Fact]
    public async Task AFailedAttemptIsRepeatedFromTheNormalBackground()
    {
        _explorer.Failures = 1;

        await SetAsync(Black);

        Assert.Equal([Black, Normal, Black], GetRequested());
        Assert.Equal(1, _waits);
        Assert.Empty(_writer.Ids);
    }

    [Fact]
    public async Task ItWaitsForExplorerToOpen()
    {
        _explorer.Process = null;

        await SetAsync(Black);
        Assert.Empty(_explorer.Requests);
        Assert.Equal(405, Assert.Single(_writer.Ids));

        _explorer.Process = 1;
        await RecheckAsync();
        Assert.Equal([Black], GetRequested());
    }

    [Fact]
    public async Task ItStopsTryingAndReportsIt()
    {
        _explorer.Failures = int.MaxValue;

        await SetAsync(Black);

        Assert.Equal(TaskbarKeeper.MaximumAttempts - 1, _waits);
        Assert.Equal(405, Assert.Single(_writer.Ids));
        Assert.Equal(0, _surrenders);
    }

    [Fact]
    public async Task OnlyABackgroundThatWasAppliedIsReportedAsShown()
    {
        await SetAsync(Black);
        await SetAsync(Transparent);
        await SetAsync(Normal);
        Assert.Equal([Black, Transparent, Normal], _shown);

        _explorer.Failures = int.MaxValue;
        await SetAsync(Black);
        Assert.Equal([Black, Transparent, Normal], _shown);
    }

    [Fact]
    public async Task AFailureReportsTheNormalBackgroundOnlyIfAnotherWasWanted()
    {
        await SetAsync(Black);
        _explorer.Failures = int.MaxValue;
        await SetAsync(Normal);
        Assert.Equal([Black], _shown);

        await SetAsync(Transparent);
        Assert.Equal([Black, Normal], _shown);
    }

    [Fact]
    public async Task GivingUpReportsTheNormalBackground()
    {
        await SetAsync(Black);
        await RestartExplorerAsync(2);
        await RestartExplorerAsync(3);

        Assert.Equal([Black, Normal], _shown);
    }

    [Fact]
    public async Task TheBackgroundReturnsWhenExplorerRestarts()
    {
        await SetAsync(Black);

        await RestartExplorerAsync(2);

        Assert.Equal([(1, Black), (2, Black)], _explorer.Requests);
        Assert.Equal(0, _surrenders);
    }

    [Fact]
    public async Task ItGivesUpWhenExplorerClosesAgainWithinAMinute()
    {
        await SetAsync(Black);
        await RestartExplorerAsync(2);
        _clock.Advance(TaskbarKeeper.RepeatedCloseLimit - Second);

        await RestartExplorerAsync(3);
        await RecheckAsync();

        Assert.Equal([(1, Black), (2, Black)], _explorer.Requests);
        Assert.Equal(1, _surrenders);
        Assert.Equal(406, Assert.Single(_writer.Ids));
    }

    [Fact]
    public async Task ItContinuesWhenExplorerClosesAgainLater()
    {
        await SetAsync(Black);
        await RestartExplorerAsync(2);
        _clock.Advance(TaskbarKeeper.RepeatedCloseLimit);

        await RestartExplorerAsync(3);

        Assert.Equal((3, Black), _explorer.Requests[^1]);
        Assert.Equal(0, _surrenders);
    }

    [Fact]
    public async Task ItGivesUpWhenTheChangeItselfClosesExplorer()
    {
        _explorer.Failures = int.MaxValue;
        _explorer.Applying = () => _explorer.Process++;

        await SetAsync(Black);

        Assert.Equal([(1, Black), (2, Black)], _explorer.Requests);
        Assert.Equal(1, _surrenders);
        Assert.Equal(406, Assert.Single(_writer.Ids));
    }

    [Fact]
    public async Task TheUserCanChooseAgainAfterItGaveUp()
    {
        await SetAsync(Black);
        await RestartExplorerAsync(2);
        await RestartExplorerAsync(3);

        await SetAsync(Transparent);

        Assert.Equal((3, Transparent), _explorer.Requests[^1]);
        Assert.Equal(1, _surrenders);
    }

    [Fact]
    public async Task ClosingExplorerWithTheNormalBackgroundDoesNotCount()
    {
        await SetAsync(Black);
        await SetAsync(Normal);
        await RestartExplorerAsync(2);
        await SetAsync(Black);
        await RestartExplorerAsync(3);

        Assert.Equal((3, Black), _explorer.Requests[^1]);
        Assert.Equal(0, _surrenders);
    }

    [Theory]
    [InlineData(TaskbarBackground.Black)]
    [InlineData(TaskbarBackground.Normal)]
    public async Task ChoosingTheSameBackgroundAgainRetriesAfterAFailure(TaskbarBackground background)
    {
        await SetAsync(Transparent);
        _explorer.Failures = int.MaxValue;
        await SetAsync(background);
        _explorer.Failures = 0;
        _explorer.Requests.Clear();

        await SetAsync(background);
        await SetAsync(background);

        Assert.Equal(background, GetRequested().Last());
        Assert.Single(GetRequested(), requested => requested == background);
    }

    [Fact]
    public async Task TheNormalBackgroundIsRequestedWhenExplorerIsBrieflyUnreachable()
    {
        await SetAsync(Black);
        _explorer.Process = null;
        _explorer.Unreachable.Add(1);

        await SetAsync(Normal);
        Assert.Equal(405, Assert.Single(_writer.Ids));

        _explorer.Process = 1;
        await SetAsync(Normal);
        Assert.Equal([Black, Normal], GetRequested());
    }

    [Theory]
    [InlineData(TaskbarBackground.Normal, "normal")]
    [InlineData(TaskbarBackground.Transparent, "transparent")]
    [InlineData(TaskbarBackground.Black, "black")]
    public void EveryBackgroundHasTheNameTheLibraryExpects(TaskbarBackground background, string name)
    {
        Assert.Equal(name, WindowsExplorer.GetName(background));
    }

    private Task SetAsync(TaskbarBackground background)
    {
        _keeper.SetBackground(background);

        return _keeper.Work;
    }

    private Task RecheckAsync()
    {
        _keeper.Recheck();

        return _keeper.Work;
    }

    private Task RestartExplorerAsync(int process)
    {
        _explorer.Process = process;

        return RecheckAsync();
    }

    private IEnumerable<TaskbarBackground> GetRequested()
    {
        return _explorer.Requests.Select(request => request.Background);
    }
}
