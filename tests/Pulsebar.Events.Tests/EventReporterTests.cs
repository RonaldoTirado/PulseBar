using Pulsebar.Channel;
using Pulsebar.Core.Measurements;

namespace Pulsebar.Events.Tests;

public class EventReporterTests
{
    private readonly FakeEventWriter _writer = new();
    private readonly FakeClock _clock = new();
    private readonly EventReporter _reporter;

    public EventReporterTests()
    {
        _reporter = new EventReporter(_writer, _clock);
    }

    [Fact]
    public void StartAndStopAreAlwaysWritten()
    {
        _reporter.ReportServiceStarted();
        _reporter.ReportServiceStopped();
        _reporter.ReportServiceStarted();

        Assert.Equal([100, 101, 100], _writer.Entries.Select(entry => entry.Id));
    }

    [Fact]
    public void ARepeatedFailureIsWrittenOnceAndThenSummarized()
    {
        FailCpu(times: 5);
        Assert.Single(_writer.Entries);

        _clock.Advance(TimeSpan.FromHours(1));
        FailCpu(times: 3);

        Assert.Equal(2, _writer.Entries.Count);
        Assert.EndsWith("Omitted since the previous entry: 4.", _writer.Entries[1].Message, StringComparison.Ordinal);
    }

    [Fact]
    public void DifferentFailuresAreWrittenSeparately()
    {
        FailCpu(times: 1);
        _reporter.ReportFailedRead(ComponentKind.Ram, cause: null);
        _reporter.ReportFailedRead(ComponentKind.Cpu, new InvalidOperationException());
        _reporter.ReportMissingDriver();

        Assert.Equal([201, 201, 201, 200], _writer.Entries.Select(entry => entry.Id));
    }

    [Fact]
    public void ChannelProblemsAreWrittenOnceEach()
    {
        for (var i = 0; i < 3; i++)
        {
            _reporter.ReportRejectedRequest(RejectionReason.InvalidRequest);
            _reporter.ReportRejectedRequest(RejectionReason.TimedOut);
            _reporter.ReportUntrustedServer();
        }

        Assert.Equal([300, 300, 302], _writer.Entries.Select(entry => entry.Id));
    }

    [Fact]
    public void StoppingWritesThePendingSummaryOnce()
    {
        FailCpu(times: 3);

        _reporter.ReportServiceStopped();
        _reporter.ReportServiceStopped();

        Assert.Equal([201, 201, 101, 101], _writer.Entries.Select(entry => entry.Id));
        Assert.EndsWith("Omitted since the previous entry: 2.", _writer.Entries[1].Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TheTextOfAnExceptionIsNeverWritten()
    {
        var exception = new InvalidOperationException(@"C:\Users\someone\secret.txt");

        _reporter.ReportServiceStartFailed(exception);
        _reporter.ReportFailedClose(exception);
        _reporter.ReportFailedChannel(exception);
        _reporter.ReportBarFailure(exception);
        _reporter.ReportFailedRead(ComponentKind.Cpu, exception);

        Assert.All(_writer.Entries, entry =>
        {
            Assert.Contains(nameof(InvalidOperationException), entry.Message, StringComparison.Ordinal);
            Assert.DoesNotContain("someone", entry.Message, StringComparison.Ordinal);
        });
    }

    private void FailCpu(int times)
    {
        for (var i = 0; i < times; i++)
        {
            _reporter.ReportFailedRead(ComponentKind.Cpu, cause: null);
        }
    }
}
