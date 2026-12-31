using Pulsebar.Core.Levels;
using Pulsebar.Core.Measurements;
using Pulsebar.Core.Network;
using Pulsebar.Core.Settings;

namespace Pulsebar.Bar;

internal static class BarContent
{
    private const string MissingValue = "–";

    public static IReadOnlyList<BarSegment> Create(
        IReadOnlyList<ComponentMeasurement> measurements,
        BarSettings settings)
    {
        var visible = settings.Visibility.SelectVisible([.. measurements.Select(measurement => measurement.Component)]);

        return
        [
            .. measurements
                .Where(measurement => visible.Contains(measurement.Component))
                .Select(measurement => CreateSegment(measurement, settings)),
        ];
    }

    public static BarStatus CreateStatus(
        NetworkStatus network,
        string dateTime,
        string userName,
        BarSettings settings)
    {
        return new BarStatus(
            settings.ShowsInternet ? NetworkSymbol.For(network) : null,
            settings.ShowsDateTime ? dateTime : null,
            settings.ShowsUserName ? userName : null);
    }

    private static BarSegment CreateSegment(ComponentMeasurement measurement, BarSettings settings)
    {
        var name = measurement.Component.Name;

        if (measurement.IsAsleep)
        {
            return new BarSegment(name, Usage: null, Temperature: null, IsAsleep: true);
        }

        var temperatureMetric = GetTemperatureMetric(measurement.Component.Kind);

        return new BarSegment(
            name,
            CreateValue(measurement.Usage, "%", settings.GetThresholds(Metric.Usage)),
            CreateValue(measurement.Temperature, "°", settings.GetThresholds(temperatureMetric)),
            IsAsleep: false);
    }

    private static BarValue? CreateValue(Reading reading, string unit, Thresholds thresholds)
    {
        return reading.Status switch
        {
            ReadingStatus.Available => new BarValue(
                $"{reading.Value}{unit}",
                thresholds.Evaluate(reading) ?? Level.Normal),
            ReadingStatus.Unsupported => null,
            _ => new BarValue(MissingValue, Level.Normal),
        };
    }

    private static Metric GetTemperatureMetric(ComponentKind kind)
    {
        return kind switch
        {
            ComponentKind.Cpu => Metric.CpuTemperature,
            ComponentKind.Gpu => Metric.GpuTemperature,
            ComponentKind.Ram => Metric.RamTemperature,
            _ => Metric.DiskTemperature,
        };
    }
}
