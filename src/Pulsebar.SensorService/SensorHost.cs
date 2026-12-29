using Pulsebar.Events;

namespace Pulsebar.SensorService;

internal sealed class SensorHost(EventReporter events, Action removePrivileges, Func<IDisposable> openSensors)
{
    private IDisposable? _sensors;

    public void Start()
    {
        try
        {
            removePrivileges();
            _sensors = openSensors();
        }
        catch (Exception exception)
        {
            events.ReportServiceStartFailed(exception);
            throw;
        }

        events.ReportServiceStarted();
    }

    public void Stop()
    {
        try
        {
            _sensors?.Dispose();
        }
        catch (Exception exception)
        {
            events.ReportFailedClose(exception);
        }

        _sensors = null;
        events.ReportServiceStopped();
    }
}
