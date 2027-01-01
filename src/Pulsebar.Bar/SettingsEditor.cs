using Pulsebar.Core.Measurements;
using Pulsebar.Core.Settings;

namespace Pulsebar.Bar;

internal sealed class SettingsEditor : ObservableModel
{
    private readonly BarController _controller;
    private readonly IStartup _startup;
    private SettingsDraft _draft = SettingsDraft.Empty;
    private IReadOnlyList<ComponentRow> _components = [];
    private bool? _wantedStartup;
    private int _opacityPercent;
    private bool _canApply;
    private bool _hasUnsavedChanges;
    private bool _hasStartupFailure;
    private bool _isPlacedByHand;
    private bool _showsInternet;
    private bool _showsDateTime;
    private bool _centersWindow;
    private bool _searchesUpdates;
    private bool _startsWithWindows;

    public SettingsEditor(BarController controller, IStartup startup)
    {
        _controller = controller;
        _startup = startup;
        Thresholds =
        [
            new ThresholdRow(Metric.Usage, "Uso (%)", RefreshCanApply),
            new ThresholdRow(Metric.CpuTemperature, "Temperatura de CPU (°C)", RefreshCanApply),
            new ThresholdRow(Metric.GpuTemperature, "Temperatura de GPU (°C)", RefreshCanApply),
            new ThresholdRow(Metric.RamTemperature, "Temperatura de RAM (°C)", RefreshCanApply),
            new ThresholdRow(Metric.DiskTemperature, "Temperatura de disco (°C)", RefreshCanApply),
        ];
        Anchors =
        [
            new AnchorRow(BarAnchor.TopLeft, "Izquierda superior", this),
            new AnchorRow(BarAnchor.TopCenter, "Centro superior", this),
            new AnchorRow(BarAnchor.TopRight, "Derecha superior", this),
        ];
        Refresh();
        RefreshStartup();
    }

    public IReadOnlyList<ThresholdRow> Thresholds { get; }

    public IReadOnlyList<AnchorRow> Anchors { get; }

    public bool IsPlacedByHand => _isPlacedByHand;

    public bool CanApply
    {
        get => _canApply;
        private set => Set(ref _canApply, value);
    }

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
            if (value is >= BarSettings.MinimumOpacityPercent and <= BarSettings.MaximumOpacityPercent)
            {
                Edit(_draft with { OpacityPercent = value });
            }
        }
    }

    public bool ShowsInternet
    {
        get => _showsInternet;
        set => Edit(_draft with { ShowsInternet = value });
    }

    public bool ShowsDateTime
    {
        get => _showsDateTime;
        set => Edit(_draft with { ShowsDateTime = value });
    }

    public bool CentersWindow
    {
        get => _centersWindow;
        set => Edit(_draft with { CentersWindow = value });
    }

    public bool SearchesUpdates
    {
        get => _searchesUpdates;
        set => Edit(_draft with { SearchesUpdates = value });
    }

    public bool StartsWithWindows
    {
        get => _startsWithWindows;
        set
        {
            _wantedStartup = value;
            HasStartupFailure = false;
            RefreshStartup();
        }
    }

    public bool HasStartupFailure
    {
        get => _hasStartupFailure;
        private set => Set(ref _hasStartupFailure, value);
    }

    public bool HasUnsavedChanges => _hasUnsavedChanges;

    public void SetVisibility(Component component, bool isVisible)
    {
        var detected = _controller.Components;
        var current = _draft.Visibility ?? _controller.Settings.Visibility;

        if (isVisible)
        {
            Edit(_draft with { Visibility = current.Show(component, detected) });
        }
        else if (current.TryHide(component, detected, out var updated))
        {
            Edit(_draft with { Visibility = updated });
        }
    }

    public void ChooseAnchor(BarAnchor anchor)
    {
        Edit(_draft with { Anchor = anchor });
    }

    public void Apply()
    {
        var areLimitsValid = Thresholds.Select(row => row.Validate()).ToList().TrueForAll(isValid => isValid);

        if (!CanApply || !areLimitsValid)
        {
            return;
        }

        ApplySettings();
        ApplyStartup();
        Refresh();
    }

    public void RefreshStartup()
    {
        var isEnabled = _startup.IsEnabled();
        _wantedStartup = _wantedStartup == isEnabled ? null : _wantedStartup;
        Set(ref _startsWithWindows, _wantedStartup ?? isEnabled, nameof(StartsWithWindows));
        RefreshCanApply();
    }

    public void Refresh()
    {
        var isMoving = _controller.Mode == BarMode.Moving;
        var currentAnchor = isMoving ? null : _controller.Settings.Placement.ChosenAnchor;
        _draft = _draft.Without(_controller.Settings, currentAnchor);
        var shown = _draft.ApplyTo(_controller.Settings);

        foreach (var row in Thresholds)
        {
            row.Refresh(_controller.Settings);
        }

        foreach (var row in Anchors)
        {
            row.Refresh(_draft.Anchor ?? currentAnchor);
        }

        RefreshComponents(shown.Visibility);
        Set(ref _isPlacedByHand, !isMoving && shown.Placement.ChosenAnchor is null, nameof(IsPlacedByHand));
        Set(ref _showsInternet, shown.ShowsInternet, nameof(ShowsInternet));
        Set(ref _showsDateTime, shown.ShowsDateTime, nameof(ShowsDateTime));
        Set(ref _centersWindow, shown.CentersWindow, nameof(CentersWindow));
        Set(ref _searchesUpdates, shown.SearchesUpdates, nameof(SearchesUpdates));
        Set(ref _opacityPercent, shown.OpacityPercent, nameof(OpacityPercent));
        Set(ref _hasUnsavedChanges, _controller.HasUnsavedChanges, nameof(HasUnsavedChanges));
        RefreshCanApply();
    }

    private void Edit(SettingsDraft draft)
    {
        _draft = draft;
        Refresh();
    }

    private void RefreshCanApply()
    {
        CanApply = _draft != SettingsDraft.Empty
            || _wantedStartup is not null
            || Thresholds.Any(row => row.IsEdited);
    }

    private void ApplySettings()
    {
        var draft = _draft;
        var limits = Thresholds.Where(row => row.IsEdited).Select(row => row.CreateChange()).ToList();

        if (draft == SettingsDraft.Empty && limits.Count == 0)
        {
            return;
        }

        if (draft.Anchor is not null)
        {
            _controller.CancelMove();
        }

        _controller.TryChange(settings => limits.Aggregate(draft.ApplyTo(settings), (updated, change) => change(updated)));

        foreach (var row in Thresholds)
        {
            row.Show(_controller.Settings);
        }
    }

    private void ApplyStartup()
    {
        if (_wantedStartup is { } isWanted)
        {
            HasStartupFailure = !_startup.TrySet(isWanted);
            RefreshStartup();
        }
    }

    private void RefreshComponents(ComponentVisibility visibility)
    {
        var detected = _controller.Components;

        if (!detected.SequenceEqual(Components.Select(row => row.Component)))
        {
            Components = [.. detected.Select(component => new ComponentRow(component, this))];
        }

        var visible = visibility.SelectVisible(detected);

        foreach (var row in Components)
        {
            var isVisible = visible.Contains(row.Component);

            row.Refresh(isVisible, !isVisible || visibility.TryHide(row.Component, detected, out _));
        }
    }
}
