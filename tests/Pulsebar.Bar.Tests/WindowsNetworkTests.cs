using System.Diagnostics;
using Pulsebar.Core.Network;
using Pulsebar.Events;
using Windows.Networking.Connectivity;

namespace Pulsebar.Bar.Tests;

public class WindowsNetworkTests
{
    private readonly FakeEventWriter _writer = new();
    private readonly EventReporter _events;

    public WindowsNetworkTests()
    {
        _events = new EventReporter(_writer, TimeProvider.System);
    }

    [Theory]
    [InlineData(NetworkConnectivityLevel.InternetAccess, true)]
    [InlineData(NetworkConnectivityLevel.ConstrainedInternetAccess, false)]
    [InlineData(NetworkConnectivityLevel.LocalAccess, false)]
    public void OnlyFullAccessCountsAsInternet(NetworkConnectivityLevel level, bool hasInternet)
    {
        Assert.Equal(NetworkStatus.Wifi(hasInternet, 3), WindowsNetwork.Describe(new(level, IsWifi: true, 3, IsPhysical: true)));
        Assert.Equal(NetworkStatus.Wired(hasInternet), WindowsNetwork.Describe(new(level, IsWifi: false, null, IsPhysical: true)));
    }

    [Fact]
    public void AConnectionWithoutAccessIsDisconnected()
    {
        Assert.Equal(
            NetworkStatus.Disconnected,
            WindowsNetwork.Describe(new(NetworkConnectivityLevel.None, IsWifi: true, 5, IsPhysical: true)));
    }

    [Fact]
    public void WifiWithoutSignalDataIsUnavailable()
    {
        Assert.Equal(
            NetworkStatus.Unavailable,
            WindowsNetwork.Describe(new(NetworkConnectivityLevel.InternetAccess, IsWifi: true, null, IsPhysical: true)));
    }

    [Fact]
    public void AVirtualAdapterIsNotAConnection()
    {
        var virtualAdapter = new NetworkConnection(NetworkConnectivityLevel.LocalAccess, false, null, IsPhysical: false);
        var unplugged = new NetworkConnection(NetworkConnectivityLevel.None, false, null, IsPhysical: true);
        var wifi = new NetworkConnection(NetworkConnectivityLevel.LocalAccess, true, 4, IsPhysical: true);

        Assert.Equal(
            NetworkStatus.Disconnected,
            WindowsNetwork.DescribeWithoutInternetProfile([virtualAdapter, unplugged]));
        Assert.Equal(
            NetworkStatus.Wifi(hasInternet: false, 4),
            WindowsNetwork.DescribeWithoutInternetProfile([virtualAdapter, unplugged, wifi]));
    }

    [Fact]
    public void AnUnknownAdapterIsNotPhysical()
    {
        Assert.False(PhysicalAdapter.Exists(Guid.NewGuid()));
    }

    [Fact]
    public void WindowsAnswersWithoutElevatedPermissions()
    {
        Assert.True(Enum.IsDefined(new WindowsNetwork().Read().Kind));
    }

    [Fact]
    public void AFailureIsReportedAndTheNextReadWorks()
    {
        var source = new FakeNetwork { Failure = new InvalidOperationException() };
        var network = new GuardedNetwork(source, _events, TimeSpan.FromSeconds(5));

        Assert.Equal(NetworkStatus.Unavailable, network.Read());
        Assert.Equal([400], _writer.Ids);

        source.Failure = null;
        Assert.Equal(source.Status, network.Read());
    }

    [Fact]
    public void ABlockedReadWaitsOnlyOnceAndItsLateResultIsDiscarded()
    {
        using var blocker = new ManualResetEventSlim();
        var source = new FakeNetwork { Blocker = blocker, Status = NetworkStatus.Disconnected };
        var network = new GuardedNetwork(source, _events, TimeSpan.FromSeconds(2));
        Assert.Equal(NetworkStatus.Unavailable, network.Read());

        var startedAt = Stopwatch.GetTimestamp();
        Assert.Equal(NetworkStatus.Unavailable, network.Read());
        Assert.True(Stopwatch.GetElapsedTime(startedAt) < TimeSpan.FromSeconds(1));
        Assert.Equal(1, source.ReadCount);

        source.Status = NetworkStatus.Wired(hasInternet: true);
        blocker.Set();
        SpinWait.SpinUntil(() => network.Read() != NetworkStatus.Unavailable, TimeSpan.FromSeconds(5));

        Assert.Equal(NetworkStatus.Wired(hasInternet: true), network.Read());
        Assert.InRange(source.ReadCount, 2, int.MaxValue);
    }
}
