using Pulsebar.Core.Settings;

namespace Pulsebar.Bar.Tests;

internal sealed class FakeBar : IBarView, IMeasuring, IBarShell, ITaskbar, ICentering, IUpdateSearch
{
    public IReadOnlyList<BarSegment>? Shown { get; private set; }

    public BarStatus? Status { get; private set; }

    public bool IsMovable { get; private set; }

    public ChosenPlace? Dropped { get; set; }

    public BarPlacement? Placement { get; private set; }

    public bool ReservesSpace { get; private set; }

    public BarBackground? Background { get; private set; }

    public TaskbarBackground? CopiedTaskbar { get; private set; }

    public bool HasOpenSettings { get; private set; }

    public bool HasOpenAbout { get; private set; }

    public bool HasExited { get; private set; }

    public bool ReadsInternet { get; private set; }

    public bool IsPaused { get; private set; }

    public TaskbarBackground TaskbarBackground { get; private set; }

    public bool? CentersWindow { get; private set; }

    public bool? SearchesUpdates { get; private set; }

    public int UpdateCount { get; private set; }

    public void Update(IReadOnlyList<BarSegment> segments, BarStatus status)
    {
        Shown = segments;
        Status = status;
    }

    public void Hide()
    {
        Shown = null;
    }

    public void StartMoving()
    {
        IsMovable = true;
    }

    public ChosenPlace? StopMoving()
    {
        IsMovable = false;

        return Dropped;
    }

    public void SetBackground(BarBackground background, TaskbarBackground taskbar)
    {
        Background = background;
        CopiedTaskbar = taskbar;
    }

    public void SetReservedSpace(bool reservesSpace)
    {
        ReservesSpace = reservesSpace;
    }

    public void OpenSettings()
    {
        HasOpenSettings = true;
    }

    public void OpenAbout()
    {
        HasOpenAbout = true;
    }

    public void Exit()
    {
        HasExited = true;
    }

    public void PlaceAt(BarPlacement placement)
    {
        Placement = placement;
    }

    public void ReadInternet(bool isEnabled)
    {
        ReadsInternet = isEnabled;
    }

    public void SetBackground(TaskbarBackground background)
    {
        TaskbarBackground = background;
    }

    void ICentering.SetEnabled(bool isEnabled)
    {
        CentersWindow = isEnabled;
    }

    void IUpdateSearch.SetEnabled(bool isEnabled)
    {
        SearchesUpdates = isEnabled;
    }

    public void InstallUpdate()
    {
        UpdateCount++;
    }

    public void Pause()
    {
        IsPaused = true;
    }

    public void Resume()
    {
        IsPaused = false;
    }
}
