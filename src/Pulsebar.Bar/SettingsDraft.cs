using Pulsebar.Core.Settings;

namespace Pulsebar.Bar;

internal sealed record SettingsDraft
{
    public static SettingsDraft Empty { get; } = new();

    public int? OpacityPercent { get; init; }

    public bool? ShowsInternet { get; init; }

    public bool? ShowsDateTime { get; init; }

    public bool? CentersWindow { get; init; }

    public bool? SearchesUpdates { get; init; }

    public ComponentVisibility? Visibility { get; init; }

    public BarAnchor? Anchor { get; init; }

    public BarSettings ApplyTo(BarSettings settings)
    {
        var updated = settings
            .WithInternet(ShowsInternet ?? settings.ShowsInternet)
            .WithDateTime(ShowsDateTime ?? settings.ShowsDateTime)
            .WithWindowCentering(CentersWindow ?? settings.CentersWindow)
            .WithUpdateSearch(SearchesUpdates ?? settings.SearchesUpdates)
            .WithVisibility(Visibility ?? settings.Visibility);

        if (Anchor is { } anchor)
        {
            updated = updated.WithPlacement(settings.Placement.AnchoredAt(anchor));
        }

        return OpacityPercent is { } percent && updated.TryWithOpacity(percent, out var withOpacity)
            ? withOpacity
            : updated;
    }

    public SettingsDraft Without(BarSettings current, BarAnchor? currentAnchor)
    {
        return new SettingsDraft
        {
            OpacityPercent = OpacityPercent == current.OpacityPercent ? null : OpacityPercent,
            ShowsInternet = ShowsInternet == current.ShowsInternet ? null : ShowsInternet,
            ShowsDateTime = ShowsDateTime == current.ShowsDateTime ? null : ShowsDateTime,
            CentersWindow = CentersWindow == current.CentersWindow ? null : CentersWindow,
            SearchesUpdates = SearchesUpdates == current.SearchesUpdates ? null : SearchesUpdates,
            Visibility = IsSame(Visibility, current.Visibility) ? null : Visibility,
            Anchor = Anchor == currentAnchor ? null : Anchor,
        };
    }

    private static bool IsSame(ComponentVisibility? visibility, ComponentVisibility current)
    {
        return visibility is not null
            && visibility.HiddenIds.ToHashSet(StringComparer.Ordinal).SetEquals(current.HiddenIds);
    }
}
