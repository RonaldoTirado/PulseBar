using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;

namespace Pulsebar.Core.Settings;

public sealed class BarPlacement
{
    private readonly ImmutableDictionary<string, BarPosition> _positions;

    private BarPlacement(BarAnchor anchor, string? monitorId, ImmutableDictionary<string, BarPosition> positions)
    {
        Anchor = anchor;
        MonitorId = monitorId;
        _positions = positions;
    }

    public static BarPlacement Initial { get; } = new(
        BarAnchor.TopCenter,
        monitorId: null,
        ImmutableDictionary.Create<string, BarPosition>(StringComparer.Ordinal));

    public BarAnchor Anchor { get; }

    public BarAnchor? ChosenAnchor => MonitorId is not null && _positions.ContainsKey(MonitorId) ? null : Anchor;

    public string? MonitorId { get; }

    public IReadOnlyDictionary<string, BarPosition> Positions => _positions;

    public static bool TryCreate(
        BarAnchor anchor,
        string? monitorId,
        IReadOnlyDictionary<string, BarPosition> positions,
        [NotNullWhen(true)] out BarPlacement? placement)
    {
        var isValid = Enum.IsDefined(anchor)
            && (monitorId is null || !string.IsNullOrWhiteSpace(monitorId))
            && !positions.Keys.Any(string.IsNullOrWhiteSpace)
            && (positions.Count == 0 || (monitorId is not null && positions.ContainsKey(monitorId)));

        placement = isValid
            ? new BarPlacement(anchor, monitorId, positions.ToImmutableDictionary(StringComparer.Ordinal))
            : null;

        return isValid;
    }

    public BarPlacement AnchoredAt(BarAnchor anchor)
    {
        return new BarPlacement(anchor, MonitorId, _positions.Clear());
    }

    public BarPlacement With(string monitorId, BarPosition position)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(monitorId);

        return new BarPlacement(Anchor, monitorId, _positions.SetItem(monitorId, position));
    }
}
