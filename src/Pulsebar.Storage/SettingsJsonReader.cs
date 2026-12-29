using System.Text.Json;
using Pulsebar.Core.Measurements;
using Pulsebar.Core.Settings;

namespace Pulsebar.Storage;

internal sealed class SettingsJsonReader
{
    private static readonly JsonDocumentOptions Options = new()
    {
        AllowDuplicateProperties = false,
        MaxDepth = 8,
    };

    private BarSettings _settings = BarSettings.Default;
    private bool _foundInvalidSetting;

    private SettingsJsonReader()
    {
    }

    public static LoadedSettings Read(ReadOnlyMemory<byte> json)
    {
        using var document = JsonDocument.Parse(json, Options);

        if (document.RootElement.ValueKind != JsonValueKind.Object)
        {
            return new LoadedSettings(BarSettings.Default, SettingsLoadStatus.Damaged);
        }

        var reader = new SettingsJsonReader();
        reader.ReadThresholds(document.RootElement);
        reader.ReadOpacity(document.RootElement);
        reader.ReadHiddenComponents(document.RootElement);
        reader.ReadPlacement(document.RootElement);

        return new LoadedSettings(
            reader._settings,
            reader._foundInvalidSetting ? SettingsLoadStatus.PartiallyInvalid : SettingsLoadStatus.Loaded);
    }

    private void ReadThresholds(JsonElement root)
    {
        if (!root.TryGetProperty(SettingsFields.Thresholds, out var thresholds))
        {
            return;
        }

        if (thresholds.ValueKind != JsonValueKind.Object)
        {
            _foundInvalidSetting = true;
            return;
        }

        foreach (var (metric, name) in SettingsFields.Metrics)
        {
            if (thresholds.TryGetProperty(name, out var pair))
            {
                Apply(TryReadThresholds(metric, pair, out var updated), updated);
            }
        }
    }

    private bool TryReadThresholds(Metric metric, JsonElement pair, out BarSettings? updated)
    {
        updated = null;

        return TryGetInteger(pair, SettingsFields.High, out var high)
            && TryGetInteger(pair, SettingsFields.Critical, out var critical)
            && _settings.TryWithThresholds(metric, high, critical, out updated);
    }

    private void ReadOpacity(JsonElement root)
    {
        if (!root.TryGetProperty(SettingsFields.OpacityPercent, out _))
        {
            return;
        }

        BarSettings? updated = null;
        var isValid = TryGetInteger(root, SettingsFields.OpacityPercent, out var percent)
            && _settings.TryWithOpacity(percent, out updated);

        Apply(isValid, updated);
    }

    private void ReadHiddenComponents(JsonElement root)
    {
        if (!root.TryGetProperty(SettingsFields.HiddenComponents, out var components))
        {
            return;
        }

        var isValid = components.ValueKind == JsonValueKind.Array
            && components.EnumerateArray().All(IsText);

        Apply(isValid, isValid ? _settings.WithVisibility(ReadVisibility(components)) : null);
    }

    private void ReadPlacement(JsonElement root)
    {
        if (root.TryGetProperty(SettingsFields.Placement, out var element))
        {
            var placement = TryReadPlacement(element);

            Apply(placement is not null, placement is null ? null : _settings.WithPlacement(placement));
        }
    }

    private static BarPlacement? TryReadPlacement(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Object
            || !element.TryGetProperty(SettingsFields.Monitor, out var monitor)
            || !IsText(monitor)
            || !element.TryGetProperty(SettingsFields.Positions, out var positions)
            || positions.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        var placement = BarPlacement.Initial;

        foreach (var pair in positions.EnumerateObject())
        {
            if (string.IsNullOrWhiteSpace(pair.Name)
                || !TryGetInteger(pair.Value, SettingsFields.Left, out var left)
                || !TryGetInteger(pair.Value, SettingsFields.Top, out var top)
                || !BarPosition.TryCreate(left, top, out var position))
            {
                return null;
            }

            placement = placement.With(pair.Name, position);
        }

        var monitorId = monitor.GetString()!;

        return placement.Positions.TryGetValue(monitorId, out var chosen) ? placement.With(monitorId, chosen) : null;
    }

    private static ComponentVisibility ReadVisibility(JsonElement components)
    {
        return ComponentVisibility.FromHiddenIds(components.EnumerateArray().Select(id => id.GetString()!));
    }

    private static bool IsText(JsonElement element)
    {
        return element.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(element.GetString());
    }

    private static bool TryGetInteger(JsonElement parent, string name, out int value)
    {
        value = 0;

        return parent.ValueKind == JsonValueKind.Object
            && parent.TryGetProperty(name, out var element)
            && element.ValueKind == JsonValueKind.Number
            && element.TryGetInt32(out value);
    }

    private void Apply(bool isValid, BarSettings? updated)
    {
        if (isValid && updated is not null)
        {
            _settings = updated;
        }
        else
        {
            _foundInvalidSetting = true;
        }
    }
}
