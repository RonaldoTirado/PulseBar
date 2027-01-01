using Pulsebar.Core.Network;
using Pulsebar.Events;

namespace Pulsebar.Bar;

internal sealed class GuardedNetwork(INetworkSource source, EventReporter events, NetworkTimeouts timeouts) : INetworkSource
{
    private Task<NetworkStatus>? _pending;
    private bool _isLate;
    private bool _hasAnswered;

    public NetworkStatus Read()
    {
        if (_isLate && _pending is { IsCompleted: true })
        {
            Collect(_pending);
        }

        var limit = _hasAnswered ? timeouts.Next : timeouts.First;
        _pending ??= Task.Run(source.Read);

        if (Task.WaitAny([_pending], _isLate ? TimeSpan.Zero : limit) < 0)
        {
            _isLate = true;
            events.ReportBarFailure(new TimeoutException());

            return NetworkStatus.Unavailable;
        }

        return Collect(_pending);
    }

    private NetworkStatus Collect(Task<NetworkStatus> finished)
    {
        _pending = null;
        _isLate = false;
        _hasAnswered = true;

        if (finished.Exception is { } failure)
        {
            events.ReportBarFailure(failure.InnerException ?? failure);

            return NetworkStatus.Unavailable;
        }

        return finished.Result;
    }
}
