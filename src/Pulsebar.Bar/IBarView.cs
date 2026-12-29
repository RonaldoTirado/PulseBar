namespace Pulsebar.Bar;

internal interface IBarView
{
    void Update(IReadOnlyList<BarSegment> segments);

    void Hide();

    void SetMovable(bool isMovable);
}
