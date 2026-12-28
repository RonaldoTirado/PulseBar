using Pulsebar.Core.Measurements;

namespace Pulsebar.Core.Levels;

public sealed record Thresholds
{
    public Thresholds(int high, int critical)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(high, critical);

        High = high;
        Critical = critical;
    }

    public int High { get; }

    public int Critical { get; }

    public Level? Evaluate(Reading reading)
    {
        return reading.Value switch
        {
            null => null,
            int value when value >= Critical => Level.Critical,
            int value when value >= High => Level.High,
            _ => Level.Normal,
        };
    }
}
