using System.IO;
using Pulsebar.Core.Measurements;
using Pulsebar.Core.Settings;
using Pulsebar.Events;

namespace Pulsebar.Bar;

internal sealed class BarController(
    IBarView view,
    IMeasuring measuring,
    ISettingsStore store,
    LoadedSettings loaded,
    EventReporter events,
    IBarShell shell,
    ITaskbar taskbar,
    ICentering centering,
    IUpdateSearch updates,
    Func<string> readDateTime)
{
    private readonly List<Func<BarSettings, BarSettings?>> _changesWhileUnread = [];
    private bool _isUnread = loaded.Status == SettingsLoadStatus.Unreadable;
    private Snapshot _latest = Snapshot.Empty;
    private string? _shownDateTime;
    private Version? _update;
    private TaskbarBackground _shownTaskbar = TaskbarBackground.Normal;

    public event EventHandler? Changed;

    public BarMode Mode { get; private set; }

    public BarSettings Settings { get; private set; } = loaded.Settings;

    public IReadOnlyList<Component> Components { get; private set; } = [];

    public bool HasUnsavedChanges { get; private set; }

    public IReadOnlyList<BarCommand> Commands => BarMenu.GetCommands(Mode, Settings.ReservesSpace, _update is not null);

    public string GetText(BarCommand command)
    {
        return command == BarCommand.Update ? $"Actualizar a la {_update}" : BarMenu.GetText(command);
    }

    public bool IsChecked(BarCommand command)
    {
        return command switch
        {
            BarCommand.ReserveSpace => Settings.ReservesSpace,
            BarCommand.SameBackgroundAsTaskbar => Settings.Background == BarBackground.SameAsTaskbar,
            BarCommand.TransparentBackground => Settings.Background == BarBackground.Transparent,
            BarCommand.BlackBackground => Settings.Background == BarBackground.Black,
            BarCommand.NormalTaskbar => Settings.TaskbarBackground == TaskbarBackground.Normal,
            BarCommand.TransparentTaskbar => Settings.TaskbarBackground == TaskbarBackground.Transparent,
            BarCommand.BlackTaskbar => Settings.TaskbarBackground == TaskbarBackground.Black,
            _ => false,
        };
    }

    public void Publish(Snapshot snapshot)
    {
        if (Mode == BarMode.Hidden)
        {
            return;
        }

        _latest = snapshot;
        ShowLatest();
        UpdateComponents([.. snapshot.Measurements.Select(measurement => measurement.Component)]);
    }

    public void OfferUpdate(Version? version)
    {
        _update = version;
        ShowLatestIfVisible();
    }

    public void ShowTaskbar(TaskbarBackground background)
    {
        _shownTaskbar = background;
        view.SetBackground(Settings.Background, background);
    }

    public void RefreshDateTime()
    {
        if (Mode != BarMode.Hidden
            && Settings.ShowsDateTime
            && _latest.Measurements.Count > 0
            && readDateTime() != _shownDateTime)
        {
            ShowLatest();
        }
    }

    public bool TryChange(Func<BarSettings, BarSettings?> change)
    {
        ReadPendingSettings();

        if (change(Settings) is not { } updated)
        {
            return false;
        }

        if (_isUnread)
        {
            _changesWhileUnread.Add(change);
        }

        Settings = updated;
        ShowSettings();
        Save();

        return true;
    }

    public void CancelMove()
    {
        if (Mode == BarMode.Moving)
        {
            Mode = BarMode.Fixed;
            view.StopMoving();
        }
    }

    public void Execute(BarCommand command)
    {
        if (!Commands.Any(offered => offered == command || BarMenu.GetSubmenu(offered).Contains(command)))
        {
            return;
        }

        switch (command)
        {
            case BarCommand.Move:
                StartMoving();
                break;
            case BarCommand.Fix:
                Fix();
                break;
            case BarCommand.ReserveSpace:
                ToggleReservedSpace();
                break;
            case BarCommand.Hide:
                Hide();
                break;
            case BarCommand.Show:
                Show();
                break;
            case BarCommand.Configure:
                ReadPendingSettings();
                shell.OpenSettings();
                break;
            case BarCommand.About:
                shell.OpenAbout();
                break;
            case BarCommand.Update:
                shell.InstallUpdate();
                break;
            case BarCommand.Exit:
                Exit();
                break;
            case BarCommand.SameBackgroundAsTaskbar:
                ChangeBackground(BarBackground.SameAsTaskbar);
                break;
            case BarCommand.TransparentBackground:
                ChangeBackground(BarBackground.Transparent);
                break;
            case BarCommand.BlackBackground:
                ChangeBackground(BarBackground.Black);
                break;
            case BarCommand.NormalTaskbar:
                ChangeTaskbar(TaskbarBackground.Normal);
                break;
            case BarCommand.TransparentTaskbar:
                ChangeTaskbar(TaskbarBackground.Transparent);
                break;
            case BarCommand.BlackTaskbar:
                ChangeTaskbar(TaskbarBackground.Black);
                break;
        }
    }

    private void StartMoving()
    {
        Mode = BarMode.Moving;
        view.StartMoving();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void Fix()
    {
        Mode = BarMode.Fixed;

        if (view.StopMoving() is { } chosen)
        {
            TryChange(settings =>
                settings.WithPlacement(settings.Placement.With(chosen.MonitorId, chosen.Position)));
        }
        else
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    private void ToggleReservedSpace()
    {
        var reservesSpace = !Settings.ReservesSpace;

        TryChange(settings => settings.WithReservedSpace(reservesSpace));
    }

    private void ChangeBackground(BarBackground background)
    {
        TryChange(settings => settings.WithBackground(background));
    }

    private void ChangeTaskbar(TaskbarBackground background)
    {
        TryChange(settings => settings.WithTaskbarBackground(background));
    }

    private void ReadPendingSettings()
    {
        if (!_isUnread || store.Load() is not { Status: not SettingsLoadStatus.Unreadable } current)
        {
            return;
        }

        _isUnread = false;
        Settings = _changesWhileUnread.Aggregate(current.Settings, (settings, change) => change(settings) ?? settings);
        ShowSettings();

        if (_changesWhileUnread.Count > 0)
        {
            _changesWhileUnread.Clear();
            Save();
        }
        else
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    private void ShowSettings()
    {
        view.SetBackground(Settings.Background, _shownTaskbar);
        view.SetReservedSpace(Settings.ReservesSpace);
        view.PlaceAt(Settings.Placement);
        measuring.ReadInternet(Settings.ShowsInternet);
        taskbar.SetBackground(Settings.TaskbarBackground);
        centering.SetEnabled(!_isUnread && Settings.CentersWindow);

        if (!_isUnread)
        {
            updates.SetEnabled(Settings.SearchesUpdates);
        }

        ShowLatestIfVisible();
    }

    private void ShowLatestIfVisible()
    {
        if (Mode != BarMode.Hidden && _latest.Measurements.Count > 0)
        {
            ShowLatest();
        }
    }

    private void ShowLatest()
    {
        _shownDateTime = readDateTime();
        view.Update(
            BarContent.Create(_latest.Measurements, Settings),
            BarContent.CreateStatus(_latest.Network, _shownDateTime, _update is not null, Settings));
    }

    private void UpdateComponents(IReadOnlyList<Component> detected)
    {
        if (!Components.SequenceEqual(detected))
        {
            Components = detected;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    private void Exit()
    {
        if (Mode == BarMode.Moving)
        {
            Fix();
        }

        shell.Exit();
    }

    private void Save()
    {
        try
        {
            store.Save(Settings);
            HasUnsavedChanges = false;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            HasUnsavedChanges = true;
            events.ReportFailedSave(exception);
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void Hide()
    {
        Mode = BarMode.Hidden;
        measuring.Pause();
        view.Hide();
    }

    private void Show()
    {
        Mode = BarMode.Fixed;

        if (_latest.Measurements.Count > 0)
        {
            Publish(_latest.WithoutValues());
        }

        measuring.Resume();
    }
}
