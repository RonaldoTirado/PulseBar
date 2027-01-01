using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using Pulsebar.Events;
using Pulsebar.Updates;
using Channels = System.Threading.Channels;

namespace Pulsebar.Bar.Tests;

public sealed class UpdateSearchTests : IDisposable
{
    private static readonly TimeSpan Minute = TimeSpan.FromMinutes(1);

    private readonly FakeReleases _releases = new();
    private readonly FakeEventWriter _writer = new();
    private readonly FakeClock _clock = new();
    private readonly Channels.Channel<TaskCompletionSource> _waits = Channels.Channel.CreateUnbounded<TaskCompletionSource>();
    private readonly List<Version?> _offers = [];
    private readonly string _directory = Directory.CreateTempSubdirectory("pulsebar-tests-").FullName;
    private readonly string _path;
    private readonly FakeInstallers _installers = new();
    private readonly InstallerStore _store;
    private readonly UpdateSearch _search;
    private TaskCompletionSource? _wait;

    public UpdateSearchTests()
    {
        _path = Path.Combine(_directory, "pulsebar-setup.exe");
        _store = new InstallerStore(_path, _installers);
        _search = new UpdateSearch(
            _releases,
            _store,
            new Version(1, 13, 0),
            new EventReporter(_writer, _clock),
            _clock,
            WaitAsync,
            installer => _offers.Add(installer?.Release.Version));
    }

    public void Dispose()
    {
        _search.Dispose();
        _store.Dispose();
        Directory.Delete(_directory, recursive: true);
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

        Assert.Equal(isOffered ? [_releases.Latest] : [], _offers);
        Assert.Equal(isOffered ? 1 : 0, _installers.DownloadCount);
        Assert.Equal(isOffered, File.Exists(_path));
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
        Assert.Single(_offers);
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
        Assert.Empty(_offers);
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

    [Fact]
    public async Task TheSameVersionIsDownloadedAndOfferedOnlyOnce()
    {
        await StartAsync();
        await AdvanceAsync(UpdateSearch.Interval);

        Assert.Equal([new Version(1, 14, 0)], _offers);
        Assert.Equal(1, _installers.DownloadCount);
    }

    [Fact]
    public async Task ANewerVersionReplacesTheOfferedOne()
    {
        await StartAsync();
        _releases.Latest = new Version(1, 15, 0);
        await AdvanceAsync(UpdateSearch.Interval);

        Assert.Equal([new Version(1, 14, 0), null, new Version(1, 15, 0)], _offers);
    }

    [Fact]
    public async Task AWithdrawnVersionIsNoLongerOffered()
    {
        await StartAsync();
        _releases.Latest = new Version(1, 13, 0);
        await AdvanceAsync(UpdateSearch.Interval);

        Assert.Equal([new Version(1, 14, 0), null], _offers);
        Assert.False(File.Exists(_path));
    }

    [Fact]
    public async Task AnInterruptedDownloadIsRepeatedInAnHourWithoutReportingIt()
    {
        var failures = new Exception[]
        {
            new HttpRequestException(HttpRequestError.ConnectionError),
            new HttpIOException(HttpRequestError.ResponseEnded),
            new IOException(null, new SocketException()),
            new TaskCanceledException(),
        };
        _installers.Failure = failures[0];
        await StartAsync();

        foreach (var failure in failures)
        {
            _installers.Failure = failure;
            await AdvanceAsync(UpdateSearch.RetryInterval);
        }

        Assert.Equal(failures.Length + 1, _installers.DownloadCount);
        Assert.Empty(_writer.Ids);
        Assert.Empty(_offers);

        _installers.Failure = null;
        await AdvanceAsync(UpdateSearch.RetryInterval);
        Assert.Single(_offers);
    }

    [Fact]
    public async Task ARejectedInstallerIsReportedAndNotDownloadedAgainUntilTheNextDay()
    {
        _installers.Failure = new InvalidDataException();
        await StartAsync();
        await AdvanceAsync(UpdateSearch.RetryInterval);

        Assert.Equal(1, _installers.DownloadCount);
        Assert.Equal([409], _writer.Ids);
        Assert.Empty(_offers);

        await AdvanceAsync(UpdateSearch.Interval);
        Assert.Equal(2, _installers.DownloadCount);
    }

    [Fact]
    public async Task TheInstallerThatIsStillOpenIsDeletedLaterWithoutReportingIt()
    {
        _releases.Latest = new Version(1, 13, 0);
        await File.WriteAllTextAsync(_path, "old", TestContext.Current.CancellationToken);

        await using (new FileStream(_path, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            await StartAsync();
            Assert.True(File.Exists(_path));
        }

        await AdvanceAsync(UpdateSearch.RetryInterval);
        Assert.False(File.Exists(_path));
        Assert.Empty(_writer.Ids);
    }

    [Fact]
    public async Task AnOldInstallerThatCannotBeDeletedIsReportedWithoutSearchingEveryHour()
    {
        _releases.Latest = new Version(1, 13, 0);
        await File.WriteAllTextAsync(_path, "old", TestContext.Current.CancellationToken);
        await using var open = new FileStream(_path, FileMode.Open, FileAccess.Read, FileShare.Read);

        await StartAsync();
        Assert.Empty(_writer.Ids);

        await AdvanceAsync(UpdateSearch.RetryInterval);
        Assert.Equal([409], _writer.Ids);

        await AdvanceAsync(UpdateSearch.RetryInterval);
        Assert.Equal(2, _releases.ReadCount);
    }

    [Fact]
    public async Task AnUnpublishedBarNeitherSearchesNorDeletes()
    {
        await File.WriteAllTextAsync(_path, "downloaded", TestContext.Current.CancellationToken);
        using var search = new UpdateSearch(
            _releases,
            _store,
            AppVersion.Parse("0.0.0+abc").ToVersion(),
            new EventReporter(_writer, _clock),
            _clock,
            WaitAsync,
            installer => _offers.Add(installer?.Release.Version));

        search.SetEnabled(true);
        search.SetEnabled(false);
        await search.Work;

        Assert.Equal(0, _releases.ReadCount);
        Assert.True(File.Exists(_path));
    }

    [Fact]
    public async Task AFullDiskIsReported()
    {
        _installers.Failure = new IOException();

        await StartAsync();

        Assert.Equal([409], _writer.Ids);
    }

    [Fact]
    public async Task TurningItOffDeletesTheInstaller()
    {
        await StartAsync();
        Assert.True(File.Exists(_path));

        _search.SetEnabled(false);
        await _search.Work;

        Assert.False(File.Exists(_path));
        Assert.Equal([new Version(1, 14, 0), null], _offers);
    }

    [Fact]
    public async Task ItStartsOffDeletingAnOldInstaller()
    {
        await File.WriteAllTextAsync(_path, "old", TestContext.Current.CancellationToken);

        _search.SetEnabled(false);
        await _search.Work;

        Assert.False(File.Exists(_path));
    }

    [Fact]
    public async Task ClosingKeepsTheInstallerForTheNextStart()
    {
        await StartAsync();

        _search.Dispose();
        await _search.Work;

        Assert.True(File.Exists(_path));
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
