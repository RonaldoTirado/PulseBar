using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using Pulsebar.Core.Measurements;

namespace Pulsebar.Core.Settings;

public sealed class ComponentVisibility
{
    private readonly ImmutableHashSet<string> _hiddenIds;

    private ComponentVisibility(ImmutableHashSet<string> hiddenIds)
    {
        _hiddenIds = hiddenIds;
    }

    public static ComponentVisibility AllVisible { get; } = new(ImmutableHashSet.Create<string>(StringComparer.Ordinal));

    public IReadOnlyCollection<string> HiddenIds => _hiddenIds;

    public static ComponentVisibility FromHiddenIds(IEnumerable<string> hiddenIds)
    {
        return new ComponentVisibility(hiddenIds.ToImmutableHashSet(StringComparer.Ordinal));
    }

    public IReadOnlyList<Component> SelectVisible(IReadOnlyList<Component> detected)
    {
        var visible = detected.Where(component => !_hiddenIds.Contains(component.Id)).ToList();

        return visible.Count > 0 ? visible : detected;
    }

    public bool TryHide(
        Component component,
        IReadOnlyList<Component> detected,
        [NotNullWhen(true)] out ComponentVisibility? updated)
    {
        var visible = SelectVisible(detected);
        var remainsAnotherVisible = visible.Any(other => other.Id != component.Id);

        updated = remainsAnotherVisible
            ? new ComponentVisibility(_hiddenIds.Except(visible.Select(other => other.Id)).Add(component.Id))
            : null;

        return updated is not null;
    }

    public ComponentVisibility Show(Component component, IReadOnlyList<Component> detected)
    {
        return SelectVisible(detected).Contains(component)
            ? this
            : new ComponentVisibility(_hiddenIds.Remove(component.Id));
    }
}
