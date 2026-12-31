using System.Collections.Concurrent;
using System.Diagnostics;
using Pulsebar.Core.Measurements;
using Pulsebar.Core.Network;
using Pulsebar.Events;

namespace Pulsebar.Bar.Tests;

public sealed class MeasurementLoopTests : IDisposable
{
    private readonly FakeEventWriter _writer = new();
    private readonly EventReporter _events;
    private readonly CancellationTokenSource _stopping = new(TimeSpan.FromSeconds(10));
    private readonly List<Snapshot> _published = [];
    private readonly FakeNetwork _network = new();
    private bool _readsInternet;

    public MeasurementLoopTests()
    {
        _events = new EventReporter(_writer, TimeProvider.System);
    }

    public void Dispose()
    {
        _stopping.Dispose();
    }

    [Fact]
    public async Task MeasurementsArePublishedUntilItStopsAndTheSourcesAreClosed()
    {
        using var source = new FakeSource();

        await RunUntilPublishedAsync(3, () => source);

        Assert.Equal(3, _published.Count);
        Assert.Equal(50, _published[0].Measurements[0].Temperature.Value);
        Assert.True(source.IsDisposed);
        Assert.Empty(_writer.Ids);
    }

    [Fact]
    public async Task ASourceThatCannotBeOpenedDoesNotAffectTheOthers()
    {
        using var source = new FakeSource();

        await RunUntilPublishedAsync(1, () => throw new InvalidOperationException(), () => source);

        Assert.Single(_published[0].Measurements);
        Assert.Equal([400], _writer.Ids);
    }

    [Fact]
    public async Task NothingIsPublishedWithoutComponents()
    {
        _stopping.CancelAfter(TimeSpan.FromMilliseconds(300));

        await RunUntilPublishedAsync(1, () => throw new InvalidOperationException());

        Assert.Empty(_published);
    }

    [Fact]
    public async Task TheIntervalStartsAgainAfterAPause()
    {
        using var source = new FakeSource();
        using var temperatures = new FakeSource();
        using var sources = new MeasurementSources(
            [new GuardedSource(() => source, _events, SourceTimeouts.Default, TimeProvider.System)],
            temperatures);
        var publishedAt = new ConcurrentQueue<long>();
        var loop = new MeasurementLoop(
            sources,
            _network,
            _ => publishedAt.Enqueue(Stopwatch.GetTimestamp()),
            _events,
            TimeSpan.FromMilliseconds(400));
        loop.Pause();
        var running = loop.RunAsync(_stopping.Token);
        await Task.Delay(TimeSpan.FromMilliseconds(900), TestContext.Current.CancellationToken);

        loop.Resume();
        SpinWait.SpinUntil(() => publishedAt.Count >= 2, TimeSpan.FromSeconds(5));
        await _stopping.CancelAsync();
        await running;

        var times = publishedAt.ToArray();
        Assert.True(Stopwatch.GetElapsedTime(times[0], times[1]) > TimeSpan.FromMilliseconds(300));
    }

    [Fact]
    public async Task NothingIsReadWhilePausedAndItContinuesAfterResuming()
    {
        using var source = new FakeSource();
        using var temperatures = new FakeSource();
        using var sources = new MeasurementSources(
            [new GuardedSource(() => source, _events, SourceTimeouts.Default, TimeProvider.System)],
            temperatures);
        var loop = new MeasurementLoop(sources, _network, _published.Add, _events, TimeSpan.FromMilliseconds(10));
        loop.Pause();
        var running = loop.RunAsync(_stopping.Token);

        await Task.Delay(TimeSpan.FromMilliseconds(200), TestContext.Current.CancellationToken);
        Assert.Equal(0, source.ReadCount);

        loop.Resume();
        SpinWait.SpinUntil(() => source.ReadCount > 2, TimeSpan.FromSeconds(5));
        await _stopping.CancelAsync();
        await running;

        Assert.Equal(source.ReadCount - 1, _published.Count);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task TheNetworkIsReadOnlyWhenItIsShown(bool isShown)
    {
        using var source = new FakeSource();
        _readsInternet = isShown;

        await RunUntilPublishedAsync(2, () => source);

        Assert.Equal(isShown ? 2 : 0, _network.ReadCount);
        Assert.All(
            _published,
            snapshot => Assert.Equal(isShown ? _network.Status : NetworkStatus.Unavailable, snapshot.Network));
    }

    private async Task RunUntilPublishedAsync(int count, params Func<IMeasurementSource>[] openers)
    {
        using var temperatures = new FakeSource();
        using var sources = new MeasurementSources(
            [.. openers.Select(open => new GuardedSource(open, _events, SourceTimeouts.Default, TimeProvider.System))],
            temperatures);
        var loop = new MeasurementLoop(
            sources,
            _network,
            snapshot =>
            {
                _published.Add(snapshot);

                if (_published.Count == count)
                {
                    _stopping.Cancel();
                }
            },
            _events,
            TimeSpan.FromMilliseconds(10));
        loop.ReadInternet(_readsInternet);

        await loop.RunAsync(_stopping.Token);
    }
}
