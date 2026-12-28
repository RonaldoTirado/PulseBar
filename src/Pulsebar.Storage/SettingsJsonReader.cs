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
            && components.EnumerateArray().All(IsComponentId);

        Apply(isValid, isValid ? _settings.WithVisibility(ReadVisibility(components)) : null);
    }

    private static ComponentVisibility ReadVisibility(JsonElement components)
    {
        return ComponentVisibility.FromHiddenIds(components.EnumerateArray().Select(id => id.GetString()!));
    }

    private static bool IsComponentId(JsonElement element)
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
