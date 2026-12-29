using System.ServiceProcess;

namespace Pulsebar.SensorService;

internal sealed class WindowsSensorService : ServiceBase
{
    private readonly SensorHost _host;

    public WindowsSensorService(SensorHost host)
    {
        _host = host;
        ServiceName = "pulsebar-sensors";
        AutoLog = false;
        CanShutdown = true;
    }

    protected override void OnStart(string[] args)
    {
        _host.Start();
    }

    protected override void OnStop()
    {
        _host.Stop();
    }

    protected override void OnShutdown()
    {
        _host.Stop();
    }
}
