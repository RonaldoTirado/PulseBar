namespace Pulsebar.Bar;

internal sealed record BarStatus(NetworkSymbol? Internet, string? DateTime, bool HasUpdate = false);
