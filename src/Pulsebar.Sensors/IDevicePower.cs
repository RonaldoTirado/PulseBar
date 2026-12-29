namespace Pulsebar.Sensors;

internal interface IDevicePower
{
    bool IsAsleep(string deviceId);
}
