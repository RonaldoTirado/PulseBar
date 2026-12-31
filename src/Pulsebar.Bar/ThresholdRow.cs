using System.Globalization;
using System.Runtime.CompilerServices;
using Pulsebar.Core.Measurements;
using Pulsebar.Core.Settings;

namespace Pulsebar.Bar;

internal sealed class ThresholdRow(Metric metric, string name, Action edited) : ObservableModel
{
    private string _highText = string.Empty;
    private string _criticalText = string.Empty;
    private string? _error;
    private (string High, string Critical) _shown = (string.Empty, string.Empty);

    public string Name => name;

    public string HighLabel => $"{name}: alto desde";

    public string CriticalLabel => $"{name}: crítico desde";

    public string HighText
    {
        get => _highText;
        set => Edit(ref _highText, value);
    }

    public string CriticalText
    {
        get => _criticalText;
        set => Edit(ref _criticalText, value);
    }

    public string? Error
    {
        get => _error;
        private set => Set(ref _error, value);
    }

    public bool IsEdited => (HighText, CriticalText) != _shown;

    public void Refresh(BarSettings settings)
    {
        if (!IsEdited)
        {
            Show(settings);
        }
    }

    public void Show(BarSettings settings)
    {
        var thresholds = settings.GetThresholds(metric);
        _shown = (Format(thresholds.High), Format(thresholds.Critical));
        (HighText, CriticalText) = _shown;
    }

    public bool Validate()
    {
        var isValid = !IsEdited
            || (TryParse(HighText, out var high)
                && TryParse(CriticalText, out var critical)
                && BarSettings.Default.TryWithThresholds(metric, high, critical, out _));

        Error = isValid
            ? null
            : $"No se aplicó: usa números enteros del {BarSettings.MinimumThreshold} al "
                + $"{BarSettings.GetMaximumThreshold(metric)}, con el alto menor que el crítico.";

        return isValid;
    }

    public Func<BarSettings, BarSettings> CreateChange()
    {
        return TryParse(HighText, out var high) && TryParse(CriticalText, out var critical)
            ? settings => settings.TryWithThresholds(metric, high, critical, out var updated) ? updated : settings
            : settings => settings;
    }

    private void Edit(ref string field, string value, [CallerMemberName] string? property = null)
    {
        if (field != value)
        {
            Set(ref field, value, property);
            Error = null;
            edited();
        }
    }
    private static string Format(int value)
    {
        return value.ToString(CultureInfo.InvariantCulture);
    }

    private static bool TryParse(string text, out int value)
    {
        return int.TryParse(text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out value);
    }
}
