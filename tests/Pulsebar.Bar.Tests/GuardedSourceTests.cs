using System.Diagnostics;
using Pulsebar.Core.Measurements;
using Pulsebar.Events;

namespace Pulsebar.Bar.Tests;

public sealed class GuardedSourceTests : IDisposable
{
    private static readonly SourceTimeouts Timeouts = new(
        Open: TimeSpan.FromSeconds(5),
        Read: TimeSpan.FromMilliseconds(200),
        Reopen: TimeSpan.FromSeconds(30));

    private readonly FakeEventWriter _writer = new();
    private readonly FakeClock _clock = new();
    private readonly FakeSource _source = new();

    public void Dispose()
    {
        _source.Dispose();
    }

    [Fact]
    public void ASourceThatFailsToOpenIsRetriedLater()
    {
        var attempts = 0;
        using var guarded = Guard(() => ++attempts == 1 ? throw new InvalidOperationException() : _source);

        Assert.Empty(guarded.Read());
        Assert.Empty(guarded.Read());
        Assert.Equal(1, attempts);

        _clock.Advance(Timeouts.Reopen);

        Assert.Equal(10, Assert.Single(guarded.Read()).Usage.Value);
        Assert.Equal([400], _writer.Ids);
    }

    [Fact]
    public void AFailedReadMakesItsComponentsUnavailableUntilItRecovers()
    {
        using var guarded = Guard(() => _source);
        guarded.Read();

        _source.Failure = new InvalidOperationException();
        AssertUnavailable(guarded.Read());

        _source.Failure = null;
        Assert.Equal(10, Assert.Single(guarded.Read()).Usage.Value);
    }

    [Fact]
    public void ABlockedSourceIsUnavailableAndOnlyDelaysTheFirstRead()
    {
        using var blocker = new ManualResetEventSlim();
        using var guarded = Guard(() => _source);
        guarded.Read();
        _source.Blocker = blocker;

        AssertUnavailable(guarded.Read());
        var elapsed = Stopwatch.StartNew();
        AssertUnavailable(guarded.Read());
        Assert.True(elapsed.Elapsed < Timeouts.Read);

        blocker.Set();
        SpinWait.SpinUntil(() => guarded.Read()[0].Usage.Value == 10, TimeSpan.FromSeconds(5));
        Assert.Equal(10, Assert.Single(guarded.Read()).Usage.Value);
    }

    [Fact]
    public void AResultThatArrivesLateIsReplacedByAFreshOne()
    {
        using var blocker = new ManualResetEventSlim();
        using var guarded = Guard(() => _source);
        guarded.Read();
        _source.Blocker = blocker;
        AssertUnavailable(guarded.Read());
        blocker.Set();
        Assert.True(SpinWait.SpinUntil(() => _source.FinishedCount == 2, TimeSpan.FromSeconds(5)));
        Thread.Sleep(50);

        guarded.Read();

        Assert.Equal(3, _source.FinishedCount);
    }

    [Fact]
    public void AFailureToCloseIsReported()
    {
        var guarded = Guard(() => new FakeSource { FailsToClose = true });
        guarded.Read();

        guarded.Dispose();

        Assert.Equal([400], _writer.Ids);
    }

    private static void AssertUnavailable(IReadOnlyList<ComponentMeasurement> measurements)
    {
        var measurement = Assert.Single(measurements);
        Assert.Equal("cpu", measurement.Component.Id);
        Assert.Equal(Reading.Unavailable, measurement.Usage);
    }

    private GuardedSource Guard(Func<IMeasurementSource> open)
    {
        return new GuardedSource(open, new EventReporter(_writer, TimeProvider.System), Timeouts, _clock);
    }
}
