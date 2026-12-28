namespace Pulsebar.Core.Measurements;

public readonly record struct Reading
{
    private const int MinimumUsagePercent = 0;
    private const int MaximumUsagePercent = 100;
    private const int MinimumTemperatureCelsius = 1;
    private const int MaximumTemperatureCelsius = 150;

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
        return FromRange(percent, MinimumUsagePercent, MaximumUsagePercent);
    }

    public static Reading FromTemperatureCelsius(double? celsius)
    {
        return FromRange(celsius, MinimumTemperatureCelsius, MaximumTemperatureCelsius);
    }

    private static Reading FromRange(double? rawValue, int minimum, int maximum)
    {
        if (rawValue is not double value)
        {
            return Unavailable;
        }

        var rounded = Math.Round(value, MidpointRounding.AwayFromZero);

        return rounded >= minimum && rounded <= maximum
            ? new Reading(ReadingStatus.Available, (int)rounded)
            : Unavailable;
    }
}
