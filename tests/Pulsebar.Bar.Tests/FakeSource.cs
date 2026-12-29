using Pulsebar.Core.Measurements;

namespace Pulsebar.Bar.Tests;

internal sealed class FakeSource : IMeasurementSource, ITemperatureSource, IDisposable
{
    private int _readCount;
    private int _finishedCount;

    public int ReadCount => _readCount;

    public int FinishedCount => _finishedCount;

    public bool FailsToClose { get; init; }

    public ManualResetEventSlim? Blocker { get; set; }

    public Exception? Failure { get; set; }

    public bool IsDisposed { get; private set; }

    public IReadOnlyList<ComponentMeasurement> Read()
    {
        Interlocked.Increment(ref _readCount);
        Blocker?.Wait(TimeSpan.FromSeconds(10));
        Interlocked.Increment(ref _finishedCount);

        return Failure is not null
            ? throw Failure
            : [ComponentMeasurement.Active(
                new Component(ComponentKind.Cpu, "cpu", "CPU"),
                Reading.FromUsagePercent(10),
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
