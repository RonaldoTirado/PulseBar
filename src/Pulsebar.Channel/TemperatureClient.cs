using Pulsebar.Core.Measurements;

namespace Pulsebar.Channel;

public sealed class TemperatureClient : ITemperatureSource
{
    private static readonly TimeSpan ResponseTimeout = TimeSpan.FromSeconds(2);
    private static readonly SystemTemperatures Unavailable = new(Reading.Unavailable, Reading.Unavailable);

    private readonly ChannelEndpoint _endpoint;
    private readonly IChannelReporter _reporter;

    public TemperatureClient(IChannelReporter reporter)
        : this(ChannelEndpoint.SensorService, reporter)
    {
    }

    internal TemperatureClient(ChannelEndpoint endpoint, IChannelReporter reporter)
    {
        _endpoint = endpoint;
        _reporter = reporter;
    }

    public SystemTemperatures Read()
    {
        try
        {
            return RequestAsync().GetAwaiter().GetResult();
        }
        catch (UnauthorizedAccessException)
        {
            _reporter.ReportUntrustedServer();
            return Unavailable;
        }
        catch (Exception exception)
        {
            _reporter.ReportFailedChannel(exception);
            return Unavailable;
        }
    }

    private async Task<SystemTemperatures> RequestAsync()
    {
        using var timeout = new CancellationTokenSource(ResponseTimeout);
        await using var connection = _endpoint.CreateClient();
        connection.Connect(TimeSpan.Zero);

        if (!_endpoint.IsOwnedByServer(connection))
        {
            _reporter.ReportUntrustedServer();
            return Unavailable;
        }

        await connection.WriteAsync(TemperatureMessage.Request, timeout.Token).ConfigureAwait(false);
        var response = new byte[TemperatureMessage.ResponseLength];
        await connection.ReadExactlyAsync(response, timeout.Token).ConfigureAwait(false);

        return TemperatureMessage.DecodeResponse(response);
    }
}
