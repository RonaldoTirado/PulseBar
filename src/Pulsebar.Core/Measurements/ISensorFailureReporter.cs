namespace Pulsebar.Core.Measurements;

public interface ISensorFailureReporter
{
    void ReportMissingDriver();

    void ReportFailedRead(ComponentKind kind, Exception? cause);
}
