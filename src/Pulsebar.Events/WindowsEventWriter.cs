using System.Diagnostics;

namespace Pulsebar.Events;

public sealed class WindowsEventWriter : IEventWriter
{
    private const string Source = "pulsebar";

    public void Write(EventEntry entry)
    {
        try
        {
            EventLog.WriteEntry(Source, entry.Message, ToEntryType(entry.Severity), entry.Id);
        }
        catch (Exception)
        {
            return;
        }
    }

    private static EventLogEntryType ToEntryType(EventSeverity severity)
    {
        return severity switch
        {
            EventSeverity.Error => EventLogEntryType.Error,
            EventSeverity.Warning => EventLogEntryType.Warning,
            _ => EventLogEntryType.Information,
        };
    }
}
