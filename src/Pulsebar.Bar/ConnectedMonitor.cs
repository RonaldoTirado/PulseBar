namespace Pulsebar.Bar;

internal sealed record ConnectedMonitor(string Id, Bounds Area, Bounds FreeArea, int Dpi, bool IsPrimary);
