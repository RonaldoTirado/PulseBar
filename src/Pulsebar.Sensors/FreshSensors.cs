using LibreHardwareMonitor.Hardware;

namespace Pulsebar.Sensors;

internal static class FreshSensors
{
    public static IReadOnlyList<SensorSample> Read(IHardware hardware)
    {
        ForgetPreviousValues(hardware);
        hardware.Update();

        return [.. hardware.Sensors.Select(ToSample)];
    }

    private static void ForgetPreviousValues(IHardware hardware)
    {
        foreach (var sensor in hardware.Sensors)
        {
            sensor.ResetMin();
        }
    }

    private static SensorSample ToSample(ISensor sensor)
    {
        var wasRenewed = sensor.Min is not null;

        return new SensorSample(sensor.SensorType, sensor.Name, wasRenewed ? sensor.Value : null);
    }
}
