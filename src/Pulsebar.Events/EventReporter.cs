using Pulsebar.Channel;
using Pulsebar.Core.Measurements;
using Pulsebar.Core.Settings;

namespace Pulsebar.Events;

public sealed class EventReporter : ISensorFailureReporter, IChannelReporter
{
    private readonly IEventWriter _writer;
    private readonly RepetitionFilter _failures;

    public EventReporter(IEventWriter writer, TimeProvider clock)
    {
        _writer = writer;
        _failures = new RepetitionFilter(writer, clock);
    }

    public void ReportServiceStarted()
    {
        _writer.Write(new EventEntry(100, EventSeverity.Information, "The sensor service started."));
    }

    public void ReportServiceStopped()
    {
        Flush();
        _writer.Write(new EventEntry(101, EventSeverity.Information, "The sensor service stopped."));
    }

    public void ReportServiceStartFailed(Exception cause)
    {
        _writer.Write(new EventEntry(
            102,
            EventSeverity.Error,
            $"The sensor service could not start. Cause: {Describe(cause)}."));
    }

    public void ReportFailedClose(Exception cause)
    {
        _writer.Write(new EventEntry(
            103,
            EventSeverity.Warning,
            $"The sensors could not be closed. Cause: {Describe(cause)}."));
    }

    public void ReportMissingDriver()
    {
        _failures.Write(new EventEntry(200, EventSeverity.Warning, "The PawnIO driver is not installed."));
    }

    public void ReportFailedRead(ComponentKind kind, Exception? cause)
    {
        var reason = cause is null ? "no valid value" : Describe(cause);

        _failures.Write(new EventEntry(
            201,
            EventSeverity.Warning,
            $"The {kind} sensors could not be read. Cause: {reason}."));
    }

    public void ReportRejectedRequest(RejectionReason reason)
    {
        _failures.Write(new EventEntry(
            300,
            EventSeverity.Warning,
            $"A request to the sensor service was rejected. Reason: {reason}."));
    }

    public void ReportFailedChannel(Exception cause)
    {
        _failures.Write(new EventEntry(
            301,
            EventSeverity.Warning,
            $"The channel with the sensor service failed. Cause: {Describe(cause)}."));
    }

    public void ReportUntrustedServer()
    {
        _failures.Write(new EventEntry(
            302,
            EventSeverity.Error,
            "The channel does not belong to the sensor service, so it was not used."));
    }

    public void ReportBarFailure(Exception cause)
    {
        _failures.Write(new EventEntry(
            400,
            EventSeverity.Error,
            $"The bar found an unexpected failure. Cause: {Describe(cause)}."));
    }

    public void ReportInvalidSettings(SettingsLoadStatus status)
    {
        _failures.Write(new EventEntry(
            401,
            EventSeverity.Warning,
            $"The settings file has a problem and default values were used. Status: {status}."));
    }

    public void ReportMissingIcon()
    {
        _failures.Write(new EventEntry(402, EventSeverity.Warning, "Windows did not accept the icon of the bar."));
    }

    public void ReportFailedSave(Exception cause)
    {
        _failures.Write(new EventEntry(
            403,
            EventSeverity.Warning,
            $"The settings could not be saved. Cause: {Describe(cause)}."));
    }

    public void ReportFailedStartupSetting(Exception cause)
    {
        _failures.Write(new EventEntry(
            404,
            EventSeverity.Warning,
            $"The start with Windows could not be read or changed. Cause: {Describe(cause)}."));
    }

    public void ReportFailedTaskbar()
    {
        _failures.Write(new EventEntry(
            405,
            EventSeverity.Warning,
            "The background of the Windows taskbar could not be changed."));
    }

    public void ReportUnstableTaskbar()
    {
        _failures.Write(new EventEntry(
            406,
            EventSeverity.Warning,
            "Windows Explorer closed twice in a short time, so the taskbar returned to its normal background."));
    }

    public void ReportFailedKeyboard(Exception cause)
    {
        _failures.Write(new EventEntry(
            407,
            EventSeverity.Warning,
            $"The Shift key could not be detected, so windows are not centered. Cause: {Describe(cause)}."));
    }

    public void ReportFailedUpdateSearch(Exception cause)
    {
        _failures.Write(new EventEntry(
            408,
            EventSeverity.Warning,
            $"The latest version could not be read from GitHub. Cause: {Describe(cause)}."));
    }

    public void ReportFailedUpdateDownload(Exception cause)
    {
        _failures.Write(new EventEntry(
            409,
            EventSeverity.Warning,
            $"The installer of the new version could not be prepared. Cause: {Describe(cause)}."));
    }

    public void ReportFailedUpdateLaunch(Exception cause)
    {
        _failures.Write(new EventEntry(
            410,
            EventSeverity.Warning,
            $"The installer of the new version could not be opened. Cause: {Describe(cause)}."));
    }

    public void Flush()
    {
        _failures.Flush();
    }

    private static string Describe(Exception cause)
    {
        return $"{cause.GetType().Name} (0x{cause.HResult:X8})";
    }
}
