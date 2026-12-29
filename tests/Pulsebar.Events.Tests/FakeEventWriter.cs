namespace Pulsebar.Events.Tests;

internal sealed class FakeEventWriter : IEventWriter
{
    public List<EventEntry> Entries { get; } = [];

    public void Write(EventEntry entry)
    {
        Entries.Add(entry);
    }
}
