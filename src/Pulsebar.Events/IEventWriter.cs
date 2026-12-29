namespace Pulsebar.Events;

public interface IEventWriter
{
    void Write(EventEntry entry);
}
