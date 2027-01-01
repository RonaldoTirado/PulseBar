using System.IO;
using System.Net;
using System.Net.Http;
using Pulsebar.Events;
using Channels = System.Threading.Channels;

namespace Pulsebar.Bar.Tests;

public sealed class UpdateSearchTests : IDisposable
{
    private static readonly TimeSpan Minute = TimeSpan.FromMinutes(1);

    private readonly FakeReleases _releases = new();
    private readonly FakeEventWriter _writer = new();
    private readonly FakeClock _clock = new();
    private readonly Channels.Channel<TaskCompletionSource> _waits = Channels.Channel.CreateUnbounded<TaskCompletionSource>();
    private readonly List<Version> _found = [];
    private readonly UpdateSearch _search;
    private TaskCompletionSource? _wait;

    public UpdateSearchTests()
    {
        _search = new UpdateSearch(
            _releases,
            new Version(1, 13, 0),
            new EventReporter(_writer, _clock),
            _clock,
            WaitAsync,
            release => _found.Add(release.Version));
    }

    public void Dispose()
    {
        _search.Dispose();
    }

    [Fact]
    public async Task ItSearchesAtTheStartAndOnceADay()
    {
        await StartAsync();
        Assert.Equal(1, _releases.ReadCount);

        await AdvanceAsync(UpdateSearch.Interval - Minute);
        Assert.Equal(1, _releases.ReadCount);

        await AdvanceAsync(Minute);
        Assert.Equal(2, _releases.ReadCount);

        await AdvanceAsync(UpdateSearch.Interval * 30);
        Assert.Equal(3, _releases.ReadCount);
    }

    [Theory]
    [InlineData("1.14.0", true)]
    [InlineData("1.13.1", true)]
    [InlineData("2.0.0", true)]
    [InlineData("1.13.0", false)]
    [InlineData("1.12.9", false)]
    [InlineData("1.9.0", false)]
    public async Task OnlyANewerVersionIsOffered(string latest, bool isOffered)
    {
        _releases.Latest = Version.Parse(latest);

        await StartAsync();

        Assert.Equal(isOffered ? [_releases.Latest] : [], _found);
    }

    [Fact]
    public async Task WithoutAConnectionItTriesAgainInAnHourWithoutReportingIt()
    {
        foreach (var failure in new Exception[]
        {
            new HttpRequestException(HttpRequestError.NameResolutionError),
            new HttpRequestException(HttpRequestError.ConnectionError),
            new TaskCanceledException(),
        })
        {
            _releases.Failure = failure;
            await RestartAsync();
        }

        Assert.Empty(_writer.Ids);
        var reads = _releases.ReadCount;
        _releases.Failure = null;

        await AdvanceAsync(UpdateSearch.RetryInterval - Minute);
        Assert.Equal(reads, _releases.ReadCount);

        await AdvanceAsync(Minute);
        Assert.Single(_found);
    }

    [Fact]
    public async Task ASuspiciousAnswerIsReportedAndOffersNothing()
    {
        foreach (var failure in new Exception[]
        {
            new InvalidDataException(),
            new HttpRequestException(HttpRequestError.SecureConnectionError),
            new HttpRequestException(null, null, HttpStatusCode.NotFound),
        })
        {
            _clock.Advance(UpdateSearch.RetryInterval);
            _releases.Failure = failure;
            await RestartAsync();
        }

        Assert.Equal([408, 408, 408], _writer.Ids);
        Assert.Empty(_found);
    }

    [Fact]
    public async Task AClockSetBackDoesNotStopTheSearch()
    {
        await StartAsync();

        await AdvanceAsync(TimeSpan.FromDays(-400));

        Assert.Equal(2, _releases.ReadCount);
    }

    [Fact]
    public async Task NothingIsSearchedWhileItIsOff()
    {
        _search.SetEnabled(false);
        await _search.Work;
        Assert.Equal(0, _releases.ReadCount);

        await StartAsync();
        _search.SetEnabled(true);
        _search.SetEnabled(false);
        await _search.Work.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

        Assert.Equal(1, _releases.ReadCount);
    }

    private async Task StartAsync()
    {
        _search.SetEnabled(true);
        await UntilItWaitsAsync();
    }

    private async Task RestartAsync()
    {
        _search.SetEnabled(false);
        await _search.Work;
        await StartAsync();
    }

    private async Task AdvanceAsync(TimeSpan elapsed)
    {
        _clock.Advance(elapsed);
        _wait!.SetResult();
        await UntilItWaitsAsync();
    }

    private async Task UntilItWaitsAsync()
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        limit.CancelAfter(TimeSpan.FromSeconds(10));
        _wait = await _waits.Reader.ReadAsync(limit.Token);
    }

    private Task WaitAsync(TimeSpan time, CancellationToken stopping)
    {
        var wait = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _waits.Writer.TryWrite(wait);

        return wait.Task.WaitAsync(stopping);
    }
}
