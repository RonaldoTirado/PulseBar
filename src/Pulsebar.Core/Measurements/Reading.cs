namespace Pulsebar.Core.Measurements;

public readonly record struct Reading
{
    private Reading(ReadingStatus status, int? value)
    {
        Status = status;
        Value = value;
    }

    public static Reading Unavailable { get; }

    public static Reading Unsupported { get; } = new(ReadingStatus.Unsupported, null);

    public ReadingStatus Status { get; }

    public int? Value { get; }

    public static Reading FromUsagePercent(double? percent)
    {
        return FromRange(percent, ValueRange.UsagePercent);
    }

    public static Reading FromTemperatureCelsius(double? celsius)
    {
        return FromRange(celsius, ValueRange.TemperatureCelsius);
    }

    private static Reading FromRange(double? rawValue, ValueRange range)
    {
        if (rawValue is not double value)
        {
            return Unavailable;
        }

        var rounded = Math.Round(value, MidpointRounding.AwayFromZero);

        return range.Contains(rounded)
            ? new Reading(ReadingStatus.Available, (int)rounded)
            : Unavailable;
    }
}
