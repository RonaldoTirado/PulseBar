using System.Text.RegularExpressions;

namespace Pulsebar.Sensors;

internal static partial class GpuType
{
    private const string IntelIntegratedPrefix = "/gpu-intel-integrated/";
    private const string AmdPrefix = "/gpu-amd/";

    public static bool IsIntegrated(string identifier, string fullName)
    {
        return identifier.StartsWith(IntelIntegratedPrefix, StringComparison.Ordinal)
            || (identifier.StartsWith(AmdPrefix, StringComparison.Ordinal) && AmdIntegratedName().IsMatch(fullName));
    }

    [GeneratedRegex(
        @"(\bGraphics|\bRadeon\s*(\(TM\))?\s*\d{3}M)\s*$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex AmdIntegratedName();
}
