using Pulsebar.Channel;
using Pulsebar.Events;
using Pulsebar.Sensors;

namespace Pulsebar.SensorService;

internal sealed class SensorSession : IDisposable
{
    private readonly ChannelReservation _reservation;
    private readonly TemperatureSource _sensors;
    private readonly TemperatureServer _server;

    private SensorSession(ChannelReservation reservation, TemperatureSource sensors, TemperatureServer server)
    {
        _reservation = reservation;
        _sensors = sensors;
        _server = server;
    }

    public static SensorSession Open(EventReporter events)
    {
        var reservation = ChannelReservation.Create();

        try
        {
            var sensors = TemperatureSource.Open(events);

            return new SensorSession(reservation, sensors, TemperatureServer.Start(reservation, sensors, events));
        }
        catch (Exception)
        {
            reservation.Dispose();
            throw;
        }
    }

    public void Dispose()
    {
        _server.Dispose();
        _sensors.Dispose();
        _reservation.Dispose();
    }
}
