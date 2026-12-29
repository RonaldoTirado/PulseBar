using System.IO.Pipes;
using Pulsebar.Core.Measurements;

namespace Pulsebar.Channel;

public sealed class TemperatureServer : IDisposable
{
    private static readonly TimeSpan ClientTimeout = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan StopTimeout = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan RecoveryDelay = TimeSpan.FromMilliseconds(250);

    private readonly ChannelEndpoint _endpoint;
    private readonly RecentTemperatures _temperatures;
    private readonly IChannelReporter _reporter;
    private readonly CancellationTokenSource _stopping = new();
    private readonly Task[] _workers;

    private TemperatureServer(ChannelEndpoint endpoint, ITemperatureSource source, IChannelReporter reporter)
    {
        _endpoint = endpoint;
        _temperatures = new RecentTemperatures(source, TimeProvider.System);
        _reporter = reporter;
        _workers = [.. Enumerable.Range(0, ChannelEndpoint.MaximumConnections).Select(_ => Task.Run(ServeAsync))];
    }

    public static TemperatureServer Start(
        ChannelReservation reservation,
        ITemperatureSource source,
        IChannelReporter reporter)
    {
        return new TemperatureServer(reservation.Endpoint, source, reporter);
    }

    public void Dispose()
    {
        _stopping.Cancel();

        if (!Task.WaitAll(_workers, StopTimeout))
        {
            throw new TimeoutException("A sensor read did not finish in time.");
        }

        _stopping.Dispose();
    }

    private async Task ServeAsync()
    {
        NamedPipeServerStream? instance = null;

        while (!_stopping.IsCancellationRequested)
        {
            try
            {
                instance ??= _endpoint.CreateInstance(isFirst: false);
                await instance.WaitForConnectionAsync(_stopping.Token);
                await AnswerAsync(instance);
                instance.Disconnect();
            }
            catch (OperationCanceledException) when (_stopping.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                _reporter.ReportFailedChannel(exception);
                instance?.Dispose();
                instance = null;
                await Task.Delay(RecoveryDelay, _stopping.Token).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            }
        }

        instance?.Dispose();
    }

    private async Task AnswerAsync(NamedPipeServerStream connection)
    {
        if (!ClientLocation.IsLocal(connection.SafePipeHandle))
        {
            _reporter.ReportRejectedRequest(RejectionReason.RemoteClient);
            return;
        }

        try
        {
            if (!await ReceiveRequestAsync(connection))
            {
                _reporter.ReportRejectedRequest(RejectionReason.InvalidRequest);
                return;
            }

            await SendResponseAsync(connection, TemperatureMessage.EncodeResponse(_temperatures.Read()));
        }
        catch (OperationCanceledException) when (!_stopping.IsCancellationRequested)
        {
            _reporter.ReportRejectedRequest(RejectionReason.TimedOut);
        }
        catch (IOException) when (!connection.IsConnected)
        {
            return;
        }
    }

    private async Task<bool> ReceiveRequestAsync(NamedPipeServerStream connection)
    {
        using var timeout = CreateClientTimeout();
        var buffer = new byte[TemperatureMessage.Request.Length];
        var length = await connection.ReadAsync(buffer, timeout.Token);

        return connection.IsMessageComplete && TemperatureMessage.IsRequest(buffer.AsSpan(0, length));
    }

    private async Task SendResponseAsync(NamedPipeServerStream connection, byte[] response)
    {
        using var timeout = CreateClientTimeout();
        await connection.WriteAsync(response, timeout.Token);
        await WaitForClientToCloseAsync(connection, timeout.Token);
    }

    private static async Task WaitForClientToCloseAsync(NamedPipeServerStream connection, CancellationToken timeout)
    {
        _ = await connection.ReadAsync(new byte[1], timeout);
    }

    private CancellationTokenSource CreateClientTimeout()
    {
        var timeout = CancellationTokenSource.CreateLinkedTokenSource(_stopping.Token);
        timeout.CancelAfter(ClientTimeout);

        return timeout;
    }
}
