using System.Diagnostics;
using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using Pulsebar.Core.Measurements;

namespace Pulsebar.Channel.Tests;

public sealed class ChannelTests : IDisposable
{
    private static readonly SystemTemperatures Unavailable = new(Reading.Unavailable, Reading.Unavailable);
    private static readonly SecurityIdentifier CurrentUser = WindowsIdentity.GetCurrent().User!;

    private readonly ChannelEndpoint _endpoint = new($"pulsebar-test-{Guid.NewGuid():N}", CurrentUser);
    private readonly FakeTemperatures _source = new();
    private readonly FakeReporter _serverReporter = new();
    private readonly FakeReporter _clientReporter = new();
    private ChannelReservation? _reservation;

    public void Dispose()
    {
        _reservation?.Dispose();
    }

    [Fact]
    public void TheClientReceivesTheTemperaturesRepeatedly()
    {
        using var server = StartServer();

        for (var i = 0; i < 20; i++)
        {
            Assert.Equal(_source.Current, ReadWhenFree());
        }

        Assert.Empty(_serverReporter.Rejections);
        Assert.Empty(_serverReporter.Failures);
    }

    [Theory]
    [InlineData(new byte[] { 0 })]
    [InlineData(new byte[] { (byte)'P', (byte)'B' })]
    [InlineData(new byte[] { (byte)'P', (byte)'B', 2 })]
    [InlineData(new byte[] { (byte)'P', (byte)'B', 1, 0 })]
    public async Task AnyOtherRequestIsRejectedWithoutReadingTheSensors(byte[] request)
    {
        using var server = StartServer();
        await using var connection = Connect();

        await connection.WriteAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(0, await ReadUntilClosedAsync(connection));
        Assert.Equal([RejectionReason.InvalidRequest], _serverReporter.Rejections);
        Assert.Equal(0, _source.ReadCount);
        Assert.Equal(_source.Current, ReadWhenFree());
    }

    [Fact]
    public async Task ASilentClientIsDisconnected()
    {
        using var server = StartServer();
        await using var connection = Connect();
        var elapsed = Stopwatch.StartNew();

        Assert.Equal(0, await ReadUntilClosedAsync(connection));

        Assert.InRange(elapsed.Elapsed, TimeSpan.FromMilliseconds(500), TimeSpan.FromSeconds(4));
        Assert.Equal([RejectionReason.TimedOut], _serverReporter.Rejections);
    }

    [Fact]
    public async Task AConnectionThroughTheNetworkIsRejected()
    {
        using var server = StartServer();
        await using var connection = new NamedPipeClientStream(
            "127.0.0.1",
            _endpoint.Name,
            PipeAccessRights.ReadWrite,
            PipeOptions.Asynchronous,
            TokenImpersonationLevel.Anonymous,
            HandleInheritability.None);
        connection.Connect(TimeSpan.FromSeconds(5));

        Assert.Equal(0, await ReadUntilClosedAsync(connection));
        Assert.Equal([RejectionReason.RemoteClient], _serverReporter.Rejections);
        Assert.Equal(0, _source.ReadCount);
    }

    [Fact]
    public async Task AFullChannelRejectsMoreConnectionsAndRecovers()
    {
        using var server = StartServer();
        var connections = Enumerable.Range(0, ChannelEndpoint.MaximumConnections).Select(_ => Connect()).ToList();

        Assert.Equal(Unavailable, new TemperatureClient(_endpoint, _clientReporter).Read());
        Assert.IsType<TimeoutException>(Assert.Single(_clientReporter.Failures));

        foreach (var connection in connections)
        {
            await connection.DisposeAsync();
        }

        Assert.Equal(_source.Current, ReadWhenFree());
    }

    [Fact]
    public void AMissingServerIsReportedAtOnce()
    {
        var elapsed = Stopwatch.StartNew();

        Assert.Equal(Unavailable, new TemperatureClient(_endpoint, _clientReporter).Read());

        Assert.Single(_clientReporter.Failures);
        Assert.True(elapsed.Elapsed < TimeSpan.FromSeconds(1));
    }

    [Fact]
    public async Task AnImpostorReceivesNothing()
    {
        await using var impostor = _endpoint.CreateInstance(isFirst: true);
        var expected = ChannelEndpoint.SensorService with { Name = _endpoint.Name };

        var connected = impostor.WaitForConnectionAsync(TestContext.Current.CancellationToken);
        var reading = Task.Run(new TemperatureClient(expected, _clientReporter).Read, TestContext.Current.CancellationToken);
        await connected;

        Assert.Equal(0, await impostor.ReadAsync(new byte[8], TestContext.Current.CancellationToken));
        Assert.Equal(Unavailable, await reading);
        Assert.Equal(1, _clientReporter.UntrustedServers);
    }

    [Fact]
    public async Task AServerThatNeverAnswersDoesNotBlockTheClient()
    {
        await using var silent = _endpoint.CreateInstance(isFirst: true);

        var reading = Task.Run(new TemperatureClient(_endpoint, _clientReporter).Read, TestContext.Current.CancellationToken);

        Assert.Equal(
            Unavailable,
            await reading.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
        Assert.Single(_clientReporter.Failures);
    }

    [Fact]
    public void AChannelThatDeniesAccessIsNotTrusted()
    {
        var security = new PipeSecurity();
        security.AddAccessRule(new PipeAccessRule(CurrentUser, PipeAccessRights.FullControl, AccessControlType.Deny));
        using var impostor = NamedPipeServerStreamAcl.Create(
            _endpoint.Name,
            PipeDirection.InOut,
            1,
            PipeTransmissionMode.Message,
            PipeOptions.Asynchronous,
            0,
            0,
            security);

        Assert.Equal(Unavailable, new TemperatureClient(_endpoint, _clientReporter).Read());
        Assert.Equal(1, _clientReporter.UntrustedServers);
    }

    [Fact]
    public void ANameThatIsTakenCannotBeReserved()
    {
        using var occupant = _endpoint.CreateInstance(isFirst: true);

        Assert.ThrowsAny<Exception>(() => ChannelReservation.Create(_endpoint));
    }

    [Fact]
    public void AReservationKeepsTheNameButAcceptsNoClients()
    {
        using var reservation = ChannelReservation.Create(_endpoint);

        Assert.ThrowsAny<Exception>(() => ChannelReservation.Create(_endpoint));
        Assert.Equal(Unavailable, new TemperatureClient(_endpoint, _clientReporter).Read());
        Assert.IsType<TimeoutException>(Assert.Single(_clientReporter.Failures));
    }

    [Fact]
    public void ASlowSensorIsNotARejectedRequest()
    {
        _source.Delay = TimeSpan.FromMilliseconds(1300);
        using var server = StartServer();

        Assert.Equal(_source.Current, ReadWhenFree());
        Assert.Empty(_serverReporter.Rejections);
    }

    [Fact]
    public async Task AStuckSensorDoesNotPreventTheStop()
    {
        _source.Delay = TimeSpan.FromSeconds(8);
        var server = StartServer();
        await using var connection = Connect();
        await connection.WriteAsync(TemperatureMessage.Request, TestContext.Current.CancellationToken);
        SpinWait.SpinUntil(() => _source.ReadCount > 0, TimeSpan.FromSeconds(5));
        var elapsed = Stopwatch.StartNew();

        Assert.Throws<TimeoutException>(server.Dispose);

        Assert.True(elapsed.Elapsed < TimeSpan.FromSeconds(6));
    }

    [Fact]
    public void TheServerCanStartAgainAfterStopping()
    {
        StartServer().Dispose();

        using var server = StartServer();

        Assert.Equal(_source.Current, ReadWhenFree());
    }

    private TemperatureServer StartServer()
    {
        _reservation ??= ChannelReservation.Create(_endpoint);

        return TemperatureServer.Start(_reservation, _source, _serverReporter);
    }

    private NamedPipeClientStream Connect()
    {
        var connection = _endpoint.CreateClient();
        connection.Connect(TimeSpan.FromSeconds(5));

        return connection;
    }

    private SystemTemperatures ReadWhenFree()
    {
        var client = new TemperatureClient(_endpoint, _clientReporter);
        var temperatures = Unavailable;
        SpinWait.SpinUntil(() => (temperatures = client.Read()) != Unavailable, TimeSpan.FromSeconds(5));

        return temperatures;
    }

    private static async Task<int> ReadUntilClosedAsync(NamedPipeClientStream connection)
    {
        try
        {
            return await connection.ReadAsync(new byte[8], TestContext.Current.CancellationToken);
        }
        catch (IOException)
        {
            return 0;
        }
    }
}
