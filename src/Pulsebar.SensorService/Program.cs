using System.ServiceProcess;
using Pulsebar.Events;
using Pulsebar.Sensors;
using Pulsebar.SensorService;

var events = new EventReporter(new WindowsEventWriter(), TimeProvider.System);
var host = new SensorHost(events, ProcessPrivileges.RemoveUnneeded, () => TemperatureSource.Open(events));

using var service = new WindowsSensorService(host);

try
{
    ServiceBase.Run(service);
    return 0;
}
catch (Exception)
{
    return 1;
}
