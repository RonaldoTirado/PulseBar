namespace Pulsebar.SensorService.Tests;

internal sealed class FakeSensors : IDisposable
{
    public Exception? CloseFailure { get; init; }

    public bool IsDisposed { get; private set; }

    public void Dispose()
    {
        IsDisposed = true;

        if (CloseFailure is not null)
        {
            throw CloseFailure;
        }
    }
}
