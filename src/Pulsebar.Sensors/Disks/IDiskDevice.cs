namespace Pulsebar.Sensors.Disks;

internal interface IDiskDevice : IDisposable
{
    DiskDescriptor? ReadDescriptor();

    bool ReadIsMechanical();

    DiskActivitySample? ReadActivity();

    double? ReadTemperatureCelsius();
}
