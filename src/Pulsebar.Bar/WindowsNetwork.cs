using Pulsebar.Core.Network;
using Windows.Networking.Connectivity;

namespace Pulsebar.Bar;

internal sealed class WindowsNetwork : INetworkSource
{
    public NetworkStatus Read()
    {
        return NetworkInformation.GetInternetConnectionProfile() is { } profile
            ? Describe(ToConnection(profile))
            : DescribeWithoutInternetProfile(NetworkInformation.GetConnectionProfiles().Select(ToConnection));
    }

    public static NetworkStatus DescribeWithoutInternetProfile(IEnumerable<NetworkConnection> connections)
    {
        return connections.FirstOrDefault(IsPhysicallyConnected) is { } connection
            ? Describe(connection)
            : NetworkStatus.Disconnected;
    }

    public static NetworkStatus Describe(NetworkConnection connection)
    {
        if (connection.Level == NetworkConnectivityLevel.None)
        {
            return NetworkStatus.Disconnected;
        }

        var hasInternet = connection.Level == NetworkConnectivityLevel.InternetAccess;

        return connection.IsWifi
            ? NetworkStatus.Wifi(hasInternet, connection.SignalBars)
            : NetworkStatus.Wired(hasInternet);
    }

    private static bool IsPhysicallyConnected(NetworkConnection connection)
    {
        return connection.IsPhysical && connection.Level != NetworkConnectivityLevel.None;
    }

    private static NetworkConnection ToConnection(ConnectionProfile profile)
    {
        return new NetworkConnection(
            profile.GetNetworkConnectivityLevel(),
            profile.IsWlanConnectionProfile,
            profile.GetSignalBars(),
            profile.NetworkAdapter is { } adapter && PhysicalAdapter.Exists(adapter.NetworkAdapterId));
    }
}
