using Pulsebar.Core.Measurements;

namespace Pulsebar.Channel;

internal static class TemperatureMessage
{
    public const int ResponseLength = 5;

    private const byte Version = 1;
    private const byte Unavailable = 0;
    private const byte Unsupported = 1;
    private const byte Available = 2;

    public static ReadOnlyMemory<byte> Request { get; } = new byte[] { (byte)'P', (byte)'B', Version };

    public static bool IsRequest(ReadOnlySpan<byte> message)
    {
        return message.SequenceEqual(Request.Span);
    }

    public static byte[] EncodeResponse(SystemTemperatures temperatures)
    {
        var (cpuStatus, cpuValue) = Encode(temperatures.Cpu);
        var (ramStatus, ramValue) = Encode(temperatures.Ram);

        return [Version, cpuStatus, cpuValue, ramStatus, ramValue];
    }

    public static SystemTemperatures DecodeResponse(ReadOnlySpan<byte> message)
    {
        if (message.Length != ResponseLength || message[0] != Version)
        {
            throw new InvalidDataException("The response has an unknown format.");
        }

        return new SystemTemperatures(Decode(message[1], message[2]), Decode(message[3], message[4]));
    }

    private static (byte Status, byte Value) Encode(Reading reading)
    {
        return reading.Status switch
        {
            ReadingStatus.Available => (Available, checked((byte)reading.Value!.Value)),
            ReadingStatus.Unsupported => (Unsupported, 0),
            _ => (Unavailable, 0),
        };
    }

    private static Reading Decode(byte status, byte value)
    {
        return (status, value) switch
        {
            (Available, _) => Reading.FromTemperatureCelsius(value),
            (Unsupported, 0) => Reading.Unsupported,
            (Unavailable, 0) => Reading.Unavailable,
            _ => throw new InvalidDataException("The response has an unknown status."),
        };
    }
}
