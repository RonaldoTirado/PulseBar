namespace Pulsebar.Bar;

internal interface ISpaceReservation
{
    Bounds Reserve(nint window, Bounds requested);

    void Recheck();

    void Release();
}
