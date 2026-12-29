using Pulsebar.Events;

namespace Pulsebar.SensorService.Tests;

public sealed class SensorHostTests : IDisposable
{
    private readonly FakeEventWriter _writer = new();
    private readonly FakeSensors _sensors = new();

    public void Dispose()
    {
        _sensors.Dispose();
    }

    [Fact]
    public void PrivilegesAreRemovedBeforeOpeningTheSensors()
    {
        var steps = new List<string>();
        var host = CreateHost(() => steps.Add("privileges"), () =>
        {
            steps.Add("sensors");
            return _sensors;
        });

        host.Start();

        Assert.Equal(["privileges", "sensors"], steps);
        Assert.Equal([100], _writer.Ids);
    }

    [Fact]
    public void TheSensorsAreNeverOpenedIfThePrivilegesRemain()
    {
        var wasOpened = false;
        var host = CreateHost(() => throw new InvalidOperationException(), () =>
        {
            wasOpened = true;
            return _sensors;
        });

        Assert.Throws<InvalidOperationException>(host.Start);
        Assert.False(wasOpened);
        Assert.Equal([102], _writer.Ids);
    }

    [Fact]
    public void AFailureToOpenTheSensorsPreventsTheStart()
    {
        var host = CreateHost(() => { }, () => throw new InvalidOperationException());

        Assert.Throws<InvalidOperationException>(host.Start);
        Assert.Equal([102], _writer.Ids);
    }

    [Fact]
    public void StoppingClosesTheSensors()
    {
        var host = CreateHost(() => { }, () => _sensors);
        host.Start();

        host.Stop();

        Assert.True(_sensors.IsDisposed);
        Assert.Equal([100, 101], _writer.Ids);
    }

    [Fact]
    public void AFailureToCloseTheSensorsIsReportedAndDoesNotPreventTheStop()
    {
        var host = CreateHost(() => { }, () => new FakeSensors { CloseFailure = new InvalidOperationException() });
        host.Start();

        host.Stop();

        Assert.Equal([100, 103, 101], _writer.Ids);
    }

    private SensorHost CreateHost(Action removePrivileges, Func<IDisposable> openSensors)
    {
        return new SensorHost(new EventReporter(_writer, TimeProvider.System), removePrivileges, openSensors);
    }
}
