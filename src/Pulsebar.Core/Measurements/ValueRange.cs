namespace Pulsebar.Core.Measurements;

internal readonly record struct ValueRange(int Minimum, int Maximum)
{
    public static ValueRange UsagePercent { get; } = new(0, 100);

    public static ValueRange TemperatureCelsius { get; } = new(1, 150);

    public static ValueRange For(Metric metric)
    {
        return metric == Metric.Usage ? UsagePercent : TemperatureCelsius;
    }

    public bool Contains(double value)
    {
        return value >= Minimum && value <= Maximum;
    }
}
