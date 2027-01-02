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

    public static BarSettings Fallback { get; } = BarSettings.Default.WithUpdateSearch(false);

    public static LoadedSettings Read(ReadOnlyMemory<byte> json)
    {
        using var document = JsonDocument.Parse(json, Options);

        if (document.RootElement.ValueKind != JsonValueKind.Object)
        {
            return new LoadedSettings(Fallback, SettingsLoadStatus.Damaged);
        }

        var reader = new SettingsJsonReader();
        reader.ReadThresholds(document.RootElement);
        reader.ReadBackground(document.RootElement);
        reader.ReadHiddenComponents(document.RootElement);
        reader.ReadSwitch(
            document.RootElement,
            SettingsFields.ReservesSpace,
            (settings, isOn) => settings.WithReservedSpace(isOn));
        reader.ReadSwitch(
            document.RootElement,
            SettingsFields.ShowsInternet,
            (settings, isOn) => settings.WithInternet(isOn));
        reader.ReadSwitch(
            document.RootElement,
            SettingsFields.ShowsDateTime,
            (settings, isOn) => settings.WithDateTime(isOn));
        reader.ReadSwitch(
            document.RootElement,
            SettingsFields.CentersWindow,
            (settings, isOn) => settings.WithWindowCentering(isOn));
        reader.ReadUpdateSearch(document.RootElement);
        reader.ReadTaskbarBackground(document.RootElement);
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

    private void ReadBackground(JsonElement root)
    {
        if (root.TryGetProperty(SettingsFields.Background, out var element))
        {
            var isValid = TryReadName(element, SettingsFields.Backgrounds, out var background);

            Apply(isValid, isValid ? _settings.WithBackground(background) : null);
        }
        else if (root.TryGetProperty(SettingsFields.RetiredOpacityPercent, out _))
        {
            var isValid = TryGetInteger(root, SettingsFields.RetiredOpacityPercent, out var percent)
                && percent is >= 0 and <= 100;

            Apply(isValid, _settings.WithBackground(percent == 0 ? BarBackground.Transparent : BarBackground.Black));
        }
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

    private void ReadSwitch(JsonElement root, string name, Func<BarSettings, bool, BarSettings> change)
    {
        if (root.TryGetProperty(name, out var element))
        {
            var isValid = element.ValueKind is JsonValueKind.True or JsonValueKind.False;

            Apply(isValid, isValid ? change(_settings, element.GetBoolean()) : null);
        }
    }

    private void ReadUpdateSearch(JsonElement root)
    {
        if (root.TryGetProperty(SettingsFields.SearchesUpdates, out var element))
        {
            _settings = _settings.WithUpdateSearch(element.ValueKind == JsonValueKind.True);
            _foundInvalidSetting |= element.ValueKind is not (JsonValueKind.True or JsonValueKind.False);
        }
    }

    private void ReadTaskbarBackground(JsonElement root)
    {
        if (root.TryGetProperty(SettingsFields.TaskbarBackground, out var element))
        {
            var isValid = TryReadName(element, SettingsFields.TaskbarBackgrounds, out var background);

            Apply(isValid, isValid ? _settings.WithTaskbarBackground(background) : null);
        }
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
            || !TryReadAnchor(element, out var anchor)
            || !TryReadMonitor(element, out var monitorId)
            || !element.TryGetProperty(SettingsFields.Positions, out var elements)
            || elements.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        var positions = new Dictionary<string, BarPosition>(StringComparer.Ordinal);

        foreach (var pair in elements.EnumerateObject())
        {
            if (!TryGetInteger(pair.Value, SettingsFields.Left, out var left)
                || !TryGetInteger(pair.Value, SettingsFields.Top, out var top)
                || !BarPosition.TryCreate(left, top, out var position))
            {
                return null;
            }

            positions[pair.Name] = position;
        }

        return BarPlacement.TryCreate(anchor, monitorId, positions, out var placement) ? placement : null;
    }

    private static bool TryReadAnchor(JsonElement placement, out BarAnchor anchor)
    {
        anchor = BarPlacement.Initial.Anchor;

        return !placement.TryGetProperty(SettingsFields.Anchor, out var element)
            || TryReadName(element, SettingsFields.Anchors, out anchor);
    }

    private static bool TryReadName<T>(
        JsonElement element,
        IReadOnlyList<KeyValuePair<T, string>> names,
        out T value)
        where T : struct, Enum
    {
        value = default;

        if (element.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        var name = element.GetString();

        foreach (var pair in names)
        {
            if (pair.Value == name)
            {
                value = pair.Key;
                return true;
            }
        }

        return false;
    }

    private static bool TryReadMonitor(JsonElement placement, out string? monitorId)
    {
        monitorId = null;

        if (!placement.TryGetProperty(SettingsFields.Monitor, out var element))
        {
            return true;
        }

        if (!IsText(element))
        {
            return false;
        }

        monitorId = element.GetString();

        return true;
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
