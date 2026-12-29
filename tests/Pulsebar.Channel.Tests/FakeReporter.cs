using System.Collections.Concurrent;

namespace Pulsebar.Channel.Tests;

internal sealed class FakeReporter : IChannelReporter
{
    public ConcurrentQueue<RejectionReason> Rejections { get; } = [];

    public ConcurrentQueue<Exception> Failures { get; } = [];

    public int UntrustedServers { get; private set; }

    public void ReportRejectedRequest(RejectionReason reason)
    {
        Rejections.Enqueue(reason);
    }

    public void ReportFailedChannel(Exception cause)
    {
        Failures.Enqueue(cause);
    }

    public void ReportUntrustedServer()
    {
        UntrustedServers++;
    }
}
