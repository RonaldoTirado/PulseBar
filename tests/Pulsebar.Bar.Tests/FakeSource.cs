using Pulsebar.Core.Measurements;

namespace Pulsebar.Bar.Tests;

internal sealed class FakeSource : IMeasurementSource, ITemperatureSource, IDisposable
{
    private int _readCount;

    public int ReadCount => _readCount;

    public int UsagePercent { get; set; } = 10;

    public bool FailsToClose { get; init; }

    public ManualResetEventSlim? Blocker { get; set; }

    public Exception? Failure { get; set; }

    public bool IsDisposed { get; private set; }

    public IReadOnlyList<ComponentMeasurement> Read()
    {
        var usagePercent = UsagePercent;
        Interlocked.Increment(ref _readCount);
        Blocker?.Wait(TimeSpan.FromSeconds(10));

        return Failure is not null
            ? throw Failure
            : [ComponentMeasurement.Active(
                new Component(ComponentKind.Cpu, "cpu", "CPU"),
                Reading.FromUsagePercent(usagePercent),
                Reading.Unavailable)];
    }

    SystemTemperatures ITemperatureSource.Read()
    {
        return new SystemTemperatures(Reading.FromTemperatureCelsius(50), Reading.Unsupported);
    }

    public void Dispose()
    {
        IsDisposed = true;

        if (FailsToClose)
        {
            throw new InvalidOperationException();
        }
    }
}
