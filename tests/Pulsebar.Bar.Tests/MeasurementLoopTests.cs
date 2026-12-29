using Pulsebar.Core.Measurements;
using Pulsebar.Events;

namespace Pulsebar.Bar.Tests;

public sealed class MeasurementLoopTests : IDisposable
{
    private readonly FakeEventWriter _writer = new();
    private readonly EventReporter _events;
    private readonly CancellationTokenSource _stopping = new(TimeSpan.FromSeconds(10));
    private readonly List<IReadOnlyList<ComponentMeasurement>> _published = [];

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
        Assert.Equal(50, _published[0][0].Temperature.Value);
        Assert.True(source.IsDisposed);
        Assert.Empty(_writer.Ids);
    }

    [Fact]
    public async Task ASourceThatCannotBeOpenedDoesNotAffectTheOthers()
    {
        using var source = new FakeSource();

        await RunUntilPublishedAsync(1, () => throw new InvalidOperationException(), () => source);

        Assert.Single(_published[0]);
        Assert.Equal([400], _writer.Ids);
    }

    [Fact]
    public async Task NothingIsPublishedWithoutComponents()
    {
        _stopping.CancelAfter(TimeSpan.FromMilliseconds(300));

        await RunUntilPublishedAsync(1, () => throw new InvalidOperationException());

        Assert.Empty(_published);
    }

    private async Task RunUntilPublishedAsync(int count, params Func<IMeasurementSource>[] openers)
    {
        using var temperatures = new FakeSource();
        using var sources = new MeasurementSources(
            [.. openers.Select(open => new GuardedSource(open, _events, SourceTimeouts.Default, TimeProvider.System))],
            temperatures);
        var loop = new MeasurementLoop(
            sources,
            measurements =>
            {
                _published.Add(measurements);

                if (_published.Count == count)
                {
                    _stopping.Cancel();
                }
            },
            _events,
            TimeSpan.FromMilliseconds(10));

        await loop.RunAsync(_stopping.Token);
    }
}
