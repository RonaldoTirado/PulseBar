using System.Globalization;
using System.Runtime.CompilerServices;
using Pulsebar.Core.Levels;
using Pulsebar.Core.Measurements;
using Pulsebar.Core.Settings;

namespace Pulsebar.Bar;

internal sealed class ThresholdRow(Metric metric, string name, SettingsEditor editor) : ObservableModel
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

    private bool IsEdited => (HighText, CriticalText) != _shown;

    public void Refresh(BarSettings settings)
    {
        if (!IsEdited)
        {
            ShowValues(settings.GetThresholds(metric));
        }
    }

    public void Commit()
    {
        if (!IsEdited)
        {
            return;
        }

        var isAccepted = TryParse(HighText, out var high)
            && TryParse(CriticalText, out var critical)
            && editor.TryChange(settings =>
                settings.TryWithThresholds(metric, high, critical, out var updated) ? updated : null);

        ShowValues(editor.Settings.GetThresholds(metric));
        Error = isAccepted
            ? null
            : $"No se cambió: usa números enteros del {BarSettings.MinimumThreshold} al "
                + $"{BarSettings.GetMaximumThreshold(metric)}, con el alto menor que el crítico.";
    }

    private void Edit(ref string field, string value, [CallerMemberName] string? property = null)
    {
        if (field != value)
        {
            Set(ref field, value, property);
            Error = null;
        }
    }

    private void ShowValues(Thresholds thresholds)
    {
        _shown = (Format(thresholds.High), Format(thresholds.Critical));
        (HighText, CriticalText) = _shown;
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
