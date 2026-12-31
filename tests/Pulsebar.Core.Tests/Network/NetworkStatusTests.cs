using Pulsebar.Core.Network;

namespace Pulsebar.Core.Tests.Network;

public class NetworkStatusTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    public void WifiKeepsItsSignal(int bars)
    {
        var status = NetworkStatus.Wifi(hasInternet: true, bars);

        Assert.Equal((ConnectionKind.Wifi, true, bars), (status.Kind, status.HasInternet, status.SignalBars));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(-1)]
    [InlineData(6)]
    [InlineData(255)]
    public void AnImpossibleOrMissingSignalIsUnavailable(int? bars)
    {
        Assert.Equal(NetworkStatus.Unavailable, NetworkStatus.Wifi(hasInternet: true, bars));
    }

    [Fact]
    public void ANetworkWithoutInternetIsNotTheSameAsNoNetwork()
    {
        Assert.NotEqual(NetworkStatus.Disconnected, NetworkStatus.Wired(hasInternet: false));
        Assert.NotEqual(NetworkStatus.Disconnected, NetworkStatus.Unavailable);
    }
}
