using Pulsebar.Core.Network;
using Pulsebar.Events;

namespace Pulsebar.Bar;

internal sealed class GuardedNetwork(INetworkSource source, EventReporter events, TimeSpan timeout) : INetworkSource
{
    private Task<NetworkStatus>? _pending;
    private bool _isLate;

    public static TimeSpan DefaultTimeout { get; } = TimeSpan.FromMilliseconds(500);

    public NetworkStatus Read()
    {
        if (_isLate && _pending is { IsCompleted: true })
        {
            Collect(_pending);
        }

        _pending ??= Task.Run(source.Read);

        if (Task.WaitAny([_pending], _isLate ? TimeSpan.Zero : timeout) < 0)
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

        if (finished.Exception is { } failure)
        {
            events.ReportBarFailure(failure.InnerException ?? failure);

            return NetworkStatus.Unavailable;
        }

        return finished.Result;
    }
}
