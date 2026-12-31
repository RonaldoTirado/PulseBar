using Pulsebar.Core.Network;

namespace Pulsebar.Bar;

internal sealed record NetworkSymbol(string Glyph, string Backdrop, SymbolColor Color, string Description)
{
    private const string FullWifi = "\uE701";

    private static readonly (string Glyph, SymbolColor Color)[] WifiByBars =
    [
        ("\uE872", SymbolColor.Red),
        ("\uE872", SymbolColor.Red),
        ("\uE873", SymbolColor.Orange),
        ("\uE874", SymbolColor.Yellow),
        (FullWifi, SymbolColor.Green),
        (FullWifi, SymbolColor.Green),
    ];

    public static NetworkSymbol For(NetworkStatus status)
    {
        return status switch
        {
            { Kind: ConnectionKind.None } =>
                new("\uF384", string.Empty, SymbolColor.Red, "Sin red"),
            { Kind: ConnectionKind.Wired, HasInternet: true } =>
                new("\uE839", string.Empty, SymbolColor.Plain, "Cable con internet"),
            { Kind: ConnectionKind.Wired } =>
                new("\uEB56", string.Empty, SymbolColor.Amber, "Cable sin internet"),
            { Kind: ConnectionKind.Wifi, HasInternet: true } =>
                new(
                    WifiByBars[status.SignalBars].Glyph,
                    FullWifi,
                    WifiByBars[status.SignalBars].Color,
                    $"Wi-Fi con internet, señal {status.SignalBars} de {NetworkStatus.MaximumSignalBars}"),
            { Kind: ConnectionKind.Wifi } =>
                new("\uEB63", string.Empty, SymbolColor.Amber, "Wi-Fi sin internet"),
            _ => new("\uE738", string.Empty, SymbolColor.Plain, "Estado de internet no disponible"),
        };
    }
}
