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
    Action exit)
{
    private BarSettings _settings = loaded.Settings;
    private bool _isUnread = loaded.Status == SettingsLoadStatus.Unreadable;
    private IReadOnlyList<ComponentMeasurement> _latest = [];

    public BarMode Mode { get; private set; }

    public void Publish(IReadOnlyList<ComponentMeasurement> measurements)
    {
        if (Mode == BarMode.Hidden)
        {
            return;
        }

        _latest = measurements;
        view.Update(BarContent.Create(measurements, _settings));
    }

    public void Execute(BarCommand command)
    {
        if (!BarMenu.GetCommands(Mode).Contains(command))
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
            case BarCommand.Hide:
                Hide();
                break;
            case BarCommand.Show:
                Show();
                break;
            case BarCommand.Exit:
                Exit();
                break;
        }
    }

    private void StartMoving()
    {
        Mode = BarMode.Moving;
        view.StartMoving();
    }

    private void Fix()
    {
        Mode = BarMode.Fixed;

        if (view.StopMoving() is { } chosen)
        {
            ReadPendingSettings();
            _settings = _settings.WithPlacement(_settings.Placement.With(chosen.MonitorId, chosen.Position));
            view.PlaceAt(_settings.Placement);
            Save();
        }
    }

    private void ReadPendingSettings()
    {
        if (_isUnread)
        {
            var current = store.Load();
            _isUnread = current.Status == SettingsLoadStatus.Unreadable;
            _settings = _isUnread ? _settings : current.Settings;
        }
    }

    private void Exit()
    {
        if (Mode == BarMode.Moving)
        {
            Fix();
        }

        exit();
    }

    private void Save()
    {
        try
        {
            store.Save(_settings);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            events.ReportFailedSave(exception);
        }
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

        if (_latest.Count > 0)
        {
            Publish([.. _latest.Select(measurement => measurement.WithoutValues())]);
        }

        measuring.Resume();
    }
}
