using Pulsebar.Core.Measurements;

namespace Pulsebar.Sensors.Tests;

internal sealed class FakeHardware(ComponentKind kind, params SensorSample[] sensors) : IMonitoredHardware
{
    public Component Component { get; } = new(kind, "id", "Name");

    public string? DeviceId { get; init; }

    public Exception? Failure { get; init; }

    public int RefreshCount { get; private set; }

    public IReadOnlyList<SensorSample> Refresh()
    {
        RefreshCount++;

        return Failure is null ? sensors : throw Failure;
    }
}
