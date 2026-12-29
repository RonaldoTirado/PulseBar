using System.Collections.Concurrent;
using Pulsebar.Events;

namespace Pulsebar.Bar.Tests;

internal sealed class FakeEventWriter : IEventWriter
{
    public ConcurrentQueue<int> Ids { get; } = [];

    public void Write(EventEntry entry)
    {
        Ids.Enqueue(entry.Id);
    }
}
