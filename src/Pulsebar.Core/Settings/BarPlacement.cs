using System.Collections.Immutable;

namespace Pulsebar.Core.Settings;

public sealed class BarPlacement
{
    private readonly ImmutableDictionary<string, BarPosition> _positions;

    private BarPlacement(string? monitorId, ImmutableDictionary<string, BarPosition> positions)
    {
        MonitorId = monitorId;
        _positions = positions;
    }

    public static BarPlacement Initial { get; } = new(
        monitorId: null,
        ImmutableDictionary.Create<string, BarPosition>(StringComparer.Ordinal));

    public string? MonitorId { get; }

    public IReadOnlyDictionary<string, BarPosition> Positions => _positions;

    public BarPlacement With(string monitorId, BarPosition position)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(monitorId);

        return new BarPlacement(monitorId, _positions.SetItem(monitorId, position));
    }
}
