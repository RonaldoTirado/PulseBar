using Pulsebar.Core.Levels;
using Pulsebar.Core.Network;

namespace Pulsebar.Bar;

internal sealed record NetworkSymbol(string Glyph, string Backdrop, Level Level, string Description)
{
    private const string FullWifi = "\uE701";

    private static readonly string[] WifiByBars =
        ["\uE872", "\uE872", "\uE873", "\uE874", FullWifi, FullWifi];

    public static NetworkSymbol For(NetworkStatus status)
    {
        return status switch
        {
            { Kind: ConnectionKind.None } =>
                new("\uF384", string.Empty, Level.Critical, "Sin red"),
            { Kind: ConnectionKind.Wired, HasInternet: true } =>
                new("\uE839", string.Empty, Level.Normal, "Cable con internet"),
            { Kind: ConnectionKind.Wired } =>
                new("\uEB56", string.Empty, Level.High, "Cable sin internet"),
            { Kind: ConnectionKind.Wifi, HasInternet: true } =>
                new(
                    WifiByBars[status.SignalBars],
                    FullWifi,
                    Level.Normal,
                    $"Wi-Fi con internet, señal {status.SignalBars} de {NetworkStatus.MaximumSignalBars}"),
            { Kind: ConnectionKind.Wifi } =>
                new("\uEB63", string.Empty, Level.High, "Wi-Fi sin internet"),
            _ => new("\uE738", string.Empty, Level.Normal, "Estado de internet no disponible"),
        };
    }
}
