using LibreHardwareMonitor.Hardware;
using LibreHardwareMonitor.PawnIo;
using Pulsebar.Core.Measurements;

namespace Pulsebar.Sensors;

public sealed class TemperatureSource : ITemperatureSource, IDisposable
{
    private readonly Computer _computer;
    private readonly TemperatureReader _reader;

    private TemperatureSource(Computer computer, TemperatureReader reader)
    {
        _computer = computer;
        _reader = reader;
    }

    public static TemperatureSource Open(ISensorFailureReporter failures)
    {
        if (!PawnIo.IsInstalled)
        {
            failures.ReportMissingDriver();
        }

        var computer = new Computer
        {
            IsCpuEnabled = true,
            IsMemoryEnabled = true,
        };
        computer.Open();

        return new TemperatureSource(computer, new TemperatureReader(failures));
    }

    public SystemTemperatures Read()
    {
        return _reader.Read(_computer.Hardware);
    }

    public void Dispose()
    {
        _computer.Close();
    }
}
