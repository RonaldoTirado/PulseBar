namespace Pulsebar.Core.Network;

public sealed record NetworkStatus
{
    public const int MaximumSignalBars = 5;

    private NetworkStatus(ConnectionKind kind, bool hasInternet, int signalBars)
    {
        Kind = kind;
        HasInternet = hasInternet;
        SignalBars = signalBars;
    }

    public static NetworkStatus Unavailable { get; } = new(ConnectionKind.Unknown, hasInternet: false, signalBars: 0);

    public static NetworkStatus Disconnected { get; } = new(ConnectionKind.None, hasInternet: false, signalBars: 0);

    public ConnectionKind Kind { get; }

    public bool HasInternet { get; }

    public int SignalBars { get; }

    public static NetworkStatus Wired(bool hasInternet)
    {
        return new NetworkStatus(ConnectionKind.Wired, hasInternet, signalBars: 0);
    }

    public static NetworkStatus Wifi(bool hasInternet, int? signalBars)
    {
        return signalBars is >= 0 and <= MaximumSignalBars and int bars
            ? new NetworkStatus(ConnectionKind.Wifi, hasInternet, bars)
            : Unavailable;
    }
}
