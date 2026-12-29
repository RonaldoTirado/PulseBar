namespace Pulsebar.Sensors.Tests;

public class GpuNameTests
{
    [Theory]
    [InlineData("NVIDIA GeForce GTX 1050", "GTX 1050")]
    [InlineData("Intel(R) UHD Graphics 630", "UHD 630")]
    [InlineData("Intel(R) Iris(R) Xe Graphics", "Iris Xe")]
    [InlineData("AMD Radeon RX 6600", "RX 6600")]
    [InlineData("AMD Radeon(TM) Graphics", "AMD Radeon Graphics")]
    [InlineData("Unknown Adapter", "Unknown Adapter")]
    public void RedundantWordsAreRemoved(string fullName, string expected)
    {
        Assert.Equal(expected, GpuName.Shorten(fullName));
    }
}
