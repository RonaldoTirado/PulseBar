namespace Pulsebar.Events;

internal sealed class RepetitionFilter(IEventWriter writer, TimeProvider clock)
{
    private static readonly TimeSpan SummaryInterval = TimeSpan.FromHours(1);

    private readonly Lock _lock = new();
    private readonly Dictionary<EventEntry, Repetition> _repetitions = [];

    public void Write(EventEntry entry)
    {
        lock (_lock)
        {
            var now = clock.GetTimestamp();

            if (_repetitions.TryGetValue(entry, out var previous)
                && clock.GetElapsedTime(previous.WrittenAt, now) < SummaryInterval)
            {
                _repetitions[entry] = previous with { Omitted = previous.Omitted + 1 };
                return;
            }

            writer.Write(Summarize(entry, previous.Omitted));
            _repetitions[entry] = new Repetition(now, Omitted: 0);
        }
    }

    public void Flush()
    {
        lock (_lock)
        {
            foreach (var (entry, repetition) in _repetitions.Where(pair => pair.Value.Omitted > 0))
            {
                writer.Write(Summarize(entry, repetition.Omitted));
            }

            _repetitions.Clear();
        }
    }

    private static EventEntry Summarize(EventEntry entry, int omitted)
    {
        return omitted == 0
            ? entry
            : entry with { Message = $"{entry.Message} Omitted since the previous entry: {omitted}." };
    }

    private readonly record struct Repetition(long WrittenAt, int Omitted);
}
