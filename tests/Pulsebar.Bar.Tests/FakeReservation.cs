namespace Pulsebar.Bar.Tests;

internal sealed class FakeReservation : ISpaceReservation
{
    public Bounds? Reserved { get; private set; }

    public int Rechecks { get; private set; }

    public int OccupiedByOthers { get; set; }

    public Bounds Reserve(nint window, Bounds requested)
    {
        Reserved = requested with
        {
            Top = requested.Top + OccupiedByOthers,
            Bottom = requested.Bottom + OccupiedByOthers,
        };

        return Reserved.Value;
    }

    public void Recheck()
    {
        Rechecks++;
    }

    public void Release()
    {
        Reserved = null;
    }
}
