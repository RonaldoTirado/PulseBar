using Pulsebar.Core.Settings;

namespace Pulsebar.Bar;

internal interface IBarView
{
    void Update(IReadOnlyList<BarSegment> segments);

    void Hide();

    void StartMoving();

    ChosenPlace? StopMoving();

    void PlaceAt(BarPlacement placement);
}
