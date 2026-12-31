using Pulsebar.Core.Network;

namespace Pulsebar.Bar.Tests;

internal sealed class FakeNetwork : INetworkSource
{
    private int _readCount;

    public int ReadCount => _readCount;

    public NetworkStatus Status { get; set; } = NetworkStatus.Wired(hasInternet: true);

    public ManualResetEventSlim? Blocker { get; set; }

    public Exception? Failure { get; set; }

    public NetworkStatus Read()
    {
        Interlocked.Increment(ref _readCount);
        Blocker?.Wait(TimeSpan.FromSeconds(10));

        return Failure is null ? Status : throw Failure;
    }
}
