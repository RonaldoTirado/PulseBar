using System.Text.RegularExpressions;

namespace Pulsebar.Sensors;

internal static partial class CpuName
{
    private const string Fallback = "CPU";

    public static string Shorten(string fullName)
    {
        var name = RedundantText().Replace(Trademarks().Replace(fullName, " "), " ");
        var words = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        return words.Length > 0 ? string.Join(' ', words) : Fallback;
    }

    [GeneratedRegex(@"\((R|TM)\)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Trademarks();

    [GeneratedRegex(
        @"\b(Intel|AMD|CPU|Processor|\d+th Gen|Core(?=\s+[a-z])|[a-z0-9]+-Core)\b|\s(@|with|w/)\s.*$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex RedundantText();
}
