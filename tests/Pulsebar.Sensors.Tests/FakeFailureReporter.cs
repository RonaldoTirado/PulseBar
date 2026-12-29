using Pulsebar.Core.Measurements;

namespace Pulsebar.Sensors.Tests;

internal sealed class FakeFailureReporter : ISensorFailureReporter
{
    public List<(ComponentKind Kind, Exception? Cause)> FailedReads { get; } = [];

    public void ReportMissingDriver()
    {
    }

    public void ReportFailedRead(ComponentKind kind, Exception? cause)
    {
        FailedReads.Add((kind, cause));
    }
}
