namespace Pulsebar.Core.Measurements;

public interface ITemperatureSource
{
    SystemTemperatures Read();
}
