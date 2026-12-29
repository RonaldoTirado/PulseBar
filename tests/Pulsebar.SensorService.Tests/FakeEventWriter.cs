using Pulsebar.Events;

namespace Pulsebar.SensorService.Tests;

internal sealed class FakeEventWriter : IEventWriter
{
    public List<int> Ids { get; } = [];

    public void Write(EventEntry entry)
    {
        Ids.Add(entry.Id);
    }
}
