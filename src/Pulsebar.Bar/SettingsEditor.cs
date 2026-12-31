using Pulsebar.Core.Measurements;
using Pulsebar.Core.Settings;

namespace Pulsebar.Bar;

internal sealed class SettingsEditor : ObservableModel
{
    private readonly BarController _controller;
    private readonly IStartup _startup;
    private IReadOnlyList<ComponentRow> _components = [];
    private int _opacityPercent;
    private bool _hasUnsavedChanges;
    private bool _hasStartupFailure;
    private bool _isPlacedByHand;
    private bool _showsInternet;
    private bool _showsDateTime;

    public SettingsEditor(BarController controller, IStartup startup)
    {
        _controller = controller;
        _startup = startup;
        Thresholds =
        [
            new ThresholdRow(Metric.Usage, "Uso (%)", this),
            new ThresholdRow(Metric.CpuTemperature, "Temperatura de CPU (°C)", this),
            new ThresholdRow(Metric.GpuTemperature, "Temperatura de GPU (°C)", this),
            new ThresholdRow(Metric.RamTemperature, "Temperatura de RAM (°C)", this),
            new ThresholdRow(Metric.DiskTemperature, "Temperatura de disco (°C)", this),
        ];
        Anchors =
        [
            new AnchorRow(BarAnchor.TopLeft, "Izquierda superior", this),
            new AnchorRow(BarAnchor.TopCenter, "Centro superior", this),
            new AnchorRow(BarAnchor.TopRight, "Derecha superior", this),
        ];
        Refresh();
    }

    public BarSettings Settings => _controller.Settings;

    public IReadOnlyList<ThresholdRow> Thresholds { get; }

    public IReadOnlyList<AnchorRow> Anchors { get; }

    public bool IsPlacedByHand => _isPlacedByHand;

    public IReadOnlyList<ComponentRow> Components
    {
        get => _components;
        private set => Set(ref _components, value);
    }

    public int OpacityPercent
    {
        get => _opacityPercent;
        set
        {
            if (value != Settings.OpacityPercent)
            {
                TryChange(settings => settings.TryWithOpacity(value, out var updated) ? updated : null);
            }
        }
    }

    public bool ShowsInternet
    {
        get => _showsInternet;
        set => TryChange(settings => settings.WithInternet(value));
    }

    public bool ShowsDateTime
    {
        get => _showsDateTime;
        set => TryChange(settings => settings.WithDateTime(value));
    }

    public bool StartsWithWindows
    {
        get => _startup.IsEnabled();
        set
        {
            HasStartupFailure = !_startup.TrySet(value);
            RefreshStartup();
        }
    }

    public bool HasStartupFailure
    {
        get => _hasStartupFailure;
        private set => Set(ref _hasStartupFailure, value);
    }

    public bool HasUnsavedChanges => _hasUnsavedChanges;

    public bool TryChange(Func<BarSettings, BarSettings?> change)
    {
        return _controller.TryChange(change);
    }

    public void SetVisibility(Component component, bool isVisible)
    {
        TryChange(settings => ChangeVisibility(settings, component, isVisible));
    }

    public void ChooseAnchor(BarAnchor anchor)
    {
        _controller.AnchorAt(anchor);
    }

    public void CommitThresholds()
    {
        foreach (var row in Thresholds)
        {
            row.Commit();
        }
    }

    public void RefreshStartup()
    {
        Notify(nameof(StartsWithWindows));
    }

    public void Refresh()
    {
        foreach (var row in Thresholds)
        {
            row.Refresh(Settings);
        }

        var isMoving = _controller.Mode == BarMode.Moving;
        var chosenAnchor = Settings.Placement.ChosenAnchor;

        foreach (var row in Anchors)
        {
            row.Refresh(isMoving ? null : chosenAnchor);
        }

        RefreshComponents();
        Set(ref _isPlacedByHand, !isMoving && chosenAnchor is null, nameof(IsPlacedByHand));
        Set(ref _showsInternet, Settings.ShowsInternet, nameof(ShowsInternet));
        Set(ref _showsDateTime, Settings.ShowsDateTime, nameof(ShowsDateTime));
        Set(ref _opacityPercent, Settings.OpacityPercent, nameof(OpacityPercent));
        Set(ref _hasUnsavedChanges, _controller.HasUnsavedChanges, nameof(HasUnsavedChanges));
    }

    private void RefreshComponents()
    {
        var detected = _controller.Components;

        if (!detected.SequenceEqual(Components.Select(row => row.Component)))
        {
            Components = [.. detected.Select(component => new ComponentRow(component, this))];
        }

        var visible = Settings.Visibility.SelectVisible(detected);

        foreach (var row in Components)
        {
            var isVisible = visible.Contains(row.Component);

            row.Refresh(isVisible, !isVisible || Settings.Visibility.TryHide(row.Component, detected, out _));
        }
    }

    private BarSettings? ChangeVisibility(BarSettings settings, Component component, bool isVisible)
    {
        var detected = _controller.Components;

        if (isVisible)
        {
            return settings.WithVisibility(settings.Visibility.Show(component, detected));
        }

        return settings.Visibility.TryHide(component, detected, out var updated)
            ? settings.WithVisibility(updated)
            : null;
    }
}
