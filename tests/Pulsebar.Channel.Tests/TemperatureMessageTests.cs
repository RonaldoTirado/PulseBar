using Pulsebar.Core.Measurements;

namespace Pulsebar.Channel.Tests;

public class TemperatureMessageTests
{
    public static TheoryData<int?, int?> Temperatures => new() { { 61, 43 }, { 1, 150 }, { null, 40 }, { 55, null } };

    [Theory]
    [MemberData(nameof(Temperatures))]
    public void AResponseKeepsItsValues(int? cpu, int? ram)
    {
        var expected = new SystemTemperatures(
            Reading.FromTemperatureCelsius(cpu),
            ram is null ? Reading.Unsupported : Reading.FromTemperatureCelsius(ram));

        Assert.Equal(expected, TemperatureMessage.DecodeResponse(TemperatureMessage.EncodeResponse(expected)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(151)]
    [InlineData(255)]
    public void AnImpossibleValueIsUnavailable(byte celsius)
    {
        Assert.Equal(Reading.Unavailable, TemperatureMessage.DecodeResponse([1, 2, celsius, 1, 0]).Cpu);
    }

    [Theory]
    [InlineData(new byte[0])]
    [InlineData(new byte[] { 1, 2, 60, 1 })]
    [InlineData(new byte[] { 1, 2, 60, 1, 0, 0 })]
    [InlineData(new byte[] { 2, 2, 60, 1, 0 })]
    [InlineData(new byte[] { 1, 3, 60, 1, 0 })]
    [InlineData(new byte[] { 1, 2, 60, 1, 9 })]
    [InlineData(new byte[] { 1, 0, 60, 1, 0 })]
    public void AMalformedResponseIsRejected(byte[] message)
    {
        Assert.Throws<InvalidDataException>(() => TemperatureMessage.DecodeResponse(message));
    }
}
