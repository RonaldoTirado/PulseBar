namespace Pulsebar.Sensors;

internal static class GpuDeviceId
{
    private const string PciInstancePrefix = @"PCI\";

    public static string? Normalize(string? deviceId)
    {
        return deviceId?.StartsWith(PciInstancePrefix, StringComparison.OrdinalIgnoreCase) == true
            ? deviceId.ToUpperInvariant()
            : null;
    }
}
