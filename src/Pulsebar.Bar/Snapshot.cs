using Pulsebar.Core.Measurements;
using Pulsebar.Core.Network;

namespace Pulsebar.Bar;

internal sealed record Snapshot(IReadOnlyList<ComponentMeasurement> Measurements, NetworkStatus Network)
{
    public static Snapshot Empty { get; } = new([], NetworkStatus.Unavailable);

    public Snapshot WithoutValues()
    {
        return new Snapshot(
            [.. Measurements.Select(measurement => measurement.WithoutValues())],
            NetworkStatus.Unavailable);
    }
}
