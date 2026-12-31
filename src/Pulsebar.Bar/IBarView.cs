using Pulsebar.Core.Settings;

namespace Pulsebar.Bar;

internal interface IBarView
{
    void Update(IReadOnlyList<BarSegment> segments, BarStatus status);

    void Hide();

    void StartMoving();

    ChosenPlace? StopMoving();

    void SetOpacity(int percent);

    void SetReservedSpace(bool reservesSpace);

    void PlaceAt(BarPlacement placement);
}
