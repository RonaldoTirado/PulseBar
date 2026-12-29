using LibreHardwareMonitor.Hardware;

namespace Pulsebar.Sensors;

internal readonly record struct SensorSample(SensorType Type, string Name, double? Value);
