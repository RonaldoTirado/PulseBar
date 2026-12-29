namespace Pulsebar.Bar.Tests;

internal sealed class FakeBar : IBarView, IMeasuring
{
    public IReadOnlyList<BarSegment>? Shown { get; private set; }

    public bool IsMovable { get; private set; }

    public bool IsPaused { get; private set; }

    public void Update(IReadOnlyList<BarSegment> segments)
    {
        Shown = segments;
    }

    public void Hide()
    {
        Shown = null;
    }

    public void SetMovable(bool isMovable)
    {
        IsMovable = isMovable;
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
