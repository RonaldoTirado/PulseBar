using Pulsebar.Core.Measurements;

namespace Pulsebar.Sensors;

internal interface IMonitoredHardware
{
    Component Component { get; }

    string? DeviceId { get; }

    IReadOnlyList<SensorSample> Refresh();
}
