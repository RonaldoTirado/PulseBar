using Pulsebar.Core.Measurements;

namespace Pulsebar.Sensors.Disks;

internal sealed class DiskReader : IDisposable
{
    private readonly Component _component;
    private readonly IDiskDevice _device;
    private bool _hasReportedTemperature;
    private DiskActivitySample? _previousActivity;

    public DiskReader(Component component, IDiskDevice device)
    {
        _component = component;
        _device = device;
        _previousActivity = device.ReadActivity();
    }

    public ComponentMeasurement Read()
    {
        return ComponentMeasurement.Active(_component, ReadActivity(), ReadTemperature());
    }

    public void Dispose()
    {
        _device.Dispose();
    }

    private Reading ReadActivity()
    {
        var current = _device.ReadActivity();
        var percent = _previousActivity is DiskActivitySample previous
            ? current?.GetActivityPercentSince(previous)
            : null;

        _previousActivity = current;

        return Reading.FromUsagePercent(percent);
    }

    private Reading ReadTemperature()
    {
        var celsius = _device.ReadTemperatureCelsius();
        _hasReportedTemperature |= celsius is not null;

        return _hasReportedTemperature
            ? Reading.FromTemperatureCelsius(celsius)
            : Reading.Unsupported;
    }
}
