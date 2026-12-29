using Pulsebar.Core.Measurements;

namespace Pulsebar.Channel;

internal sealed class RecentTemperatures(ITemperatureSource source, TimeProvider clock) : ITemperatureSource
{
    private static readonly TimeSpan MinimumInterval = TimeSpan.FromSeconds(1);

    private readonly Lock _lock = new();
    private (SystemTemperatures Temperatures, long ReadAt)? _latest;

    public SystemTemperatures Read()
    {
        lock (_lock)
        {
            if (_latest is { } latest && clock.GetElapsedTime(latest.ReadAt) < MinimumInterval)
            {
                return latest.Temperatures;
            }

            var temperatures = source.Read();
            _latest = (temperatures, clock.GetTimestamp());

            return temperatures;
        }
    }
}
