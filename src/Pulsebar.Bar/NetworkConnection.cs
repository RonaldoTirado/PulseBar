using Windows.Networking.Connectivity;

namespace Pulsebar.Bar;

internal sealed record NetworkConnection(
    NetworkConnectivityLevel Level,
    bool IsWifi,
    byte? SignalBars,
    bool IsPhysical);
