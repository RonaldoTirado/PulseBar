using Pulsebar.Core.Measurements;

namespace Pulsebar.Sensors;

internal sealed class ComponentReader(IDevicePower devicePower, ISensorFailureReporter failures)
{
    public ComponentMeasurement Read(IMonitoredHardware hardware)
    {
        try
        {
            return IsAsleepGpu(hardware)
                ? ComponentMeasurement.Asleep(hardware.Component)
                : Measure(hardware);
        }
        catch (Exception exception)
        {
            failures.ReportFailedRead(hardware.Component.Kind, exception);
            return ComponentMeasurement.Active(hardware.Component, Reading.Unavailable, Reading.Unavailable);
        }
    }

    private bool IsAsleepGpu(IMonitoredHardware hardware)
    {
        return hardware.Component.Kind == ComponentKind.Gpu
            && hardware.DeviceId is not null
            && devicePower.IsAsleep(hardware.DeviceId);
    }

    private static ComponentMeasurement Measure(IMonitoredHardware hardware)
    {
        var component = hardware.Component;
        var sensors = hardware.Refresh();
        var temperature = component.Kind == ComponentKind.Gpu
            ? SensorSelection.SelectGpuTemperature(sensors)
            : Reading.Unavailable;

        return ComponentMeasurement.Active(
            component,
            SensorSelection.SelectUsage(component.Kind, sensors),
            temperature);
    }
}
