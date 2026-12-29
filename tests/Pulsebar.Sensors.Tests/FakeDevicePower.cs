namespace Pulsebar.Sensors.Tests;

internal sealed class FakeDevicePower(params string[] asleepDevices) : IDevicePower
{
    public HashSet<string> AsleepDevices { get; } = [.. asleepDevices];

    public bool IsAsleep(string deviceId)
    {
        return AsleepDevices.Contains(deviceId);
    }
}
