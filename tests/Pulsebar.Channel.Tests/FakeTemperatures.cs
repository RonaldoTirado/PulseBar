using Pulsebar.Core.Measurements;

namespace Pulsebar.Channel.Tests;

internal sealed class FakeTemperatures : ITemperatureSource
{
    private int _readCount;

    public SystemTemperatures Current { get; set; } = new(Reading.FromTemperatureCelsius(61), Reading.Unsupported);

    public TimeSpan Delay { get; set; }

    public int ReadCount => _readCount;

    public SystemTemperatures Read()
    {
        Interlocked.Increment(ref _readCount);
        Thread.Sleep(Delay);

        return Current;
    }
}
