namespace Pulsebar.Bar;

internal sealed record BarSegment(string Name, BarValue? Usage, BarValue? Temperature, bool IsAsleep);
