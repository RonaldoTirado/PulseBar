namespace Pulsebar.Sensors.Tests;

public class GpuDeviceIdTests
{
    [Fact]
    public void APciInstanceIsNormalized()
    {
        Assert.Equal(@"PCI\VEN_10DE\4&1BC08064", GpuDeviceId.Normalize(@"pci\ven_10de\4&1bc08064"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("0x56A0")]
    public void AnythingElseIsNotADeviceInstance(string? deviceId)
    {
        Assert.Null(GpuDeviceId.Normalize(deviceId));
    }
}
