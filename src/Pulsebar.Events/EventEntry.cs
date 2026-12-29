namespace Pulsebar.Events;

public sealed record EventEntry(int Id, EventSeverity Severity, string Message);
