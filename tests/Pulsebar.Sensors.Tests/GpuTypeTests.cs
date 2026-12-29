namespace Pulsebar.Sensors.Tests;

public class GpuTypeTests
{
    [Theory]
    [InlineData("/gpu-intel-integrated/PCI", "Intel(R) UHD Graphics 630", true)]
    [InlineData("/gpu-amd/0", "AMD Radeon(TM) Graphics", true)]
    [InlineData("/gpu-amd/0", "AMD Radeon 780M Graphics", true)]
    [InlineData("/gpu-amd/0", "AMD Radeon(TM) 610M", true)]
    [InlineData("/gpu-amd/0", "AMD Radeon 890M", true)]
    [InlineData("/gpu-amd/0", "AMD Radeon RX 6600", false)]
    [InlineData("/gpu-amd/0", "AMD Radeon RX 7600M", false)]
    [InlineData("/gpu-amd/0", "AMD Radeon R5 M330", false)]
    [InlineData("/gpu-nvidia/0", "NVIDIA GeForce GTX 1050", false)]
    [InlineData("/gpu-intel/0", "Intel(R) Arc(TM) A770 Graphics", false)]
    public void IntegratedGpusAreRecognized(string identifier, string fullName, bool expected)
    {
        Assert.Equal(expected, GpuType.IsIntegrated(identifier, fullName));
    }
}
