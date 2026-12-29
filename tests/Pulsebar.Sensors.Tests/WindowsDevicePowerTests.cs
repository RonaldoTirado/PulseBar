namespace Pulsebar.Sensors.Tests;

public class WindowsDevicePowerTests
{
    [Theory]
    [InlineData("PCI\\DOES_NOT_EXIST\\0")]
    [InlineData("not a device")]
    [InlineData("")]
    public void AnUnknownDeviceIsNotAsleep(string deviceId)
    {
        Assert.False(new WindowsDevicePower().IsAsleep(deviceId));
    }
}
