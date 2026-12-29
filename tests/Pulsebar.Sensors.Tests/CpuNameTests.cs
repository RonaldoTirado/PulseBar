namespace Pulsebar.Sensors.Tests;

public class CpuNameTests
{
    [Theory]
    [InlineData("Intel Core i5-8300H", "i5-8300H")]
    [InlineData("Intel(R) Core(TM) i5-8300H CPU @ 2.30GHz", "i5-8300H")]
    [InlineData("12th Gen Intel(R) Core(TM) i7-12700H", "i7-12700H")]
    [InlineData("Intel(R) Core(TM) Ultra 7 155H", "Ultra 7 155H")]
    [InlineData("Intel(R) Core(TM) 7 150U", "Core 7 150U")]
    [InlineData("Intel(R) Xeon(R) W-2123 CPU @ 3.60GHz", "Xeon W-2123")]
    [InlineData("AMD Ryzen 7 5800X 8-Core Processor", "Ryzen 7 5800X")]
    [InlineData("AMD Ryzen 5 5600H with Radeon Graphics", "Ryzen 5 5600H")]
    [InlineData("AMD Ryzen AI 9 HX 370 w/ Radeon 890M", "Ryzen AI 9 HX 370")]
    [InlineData("Unknown Model", "Unknown Model")]
    [InlineData("Intel CPU", "CPU")]
    [InlineData(" ", "CPU")]
    public void OnlyTheModelRemains(string fullName, string expected)
    {
        Assert.Equal(expected, CpuName.Shorten(fullName));
    }
}
