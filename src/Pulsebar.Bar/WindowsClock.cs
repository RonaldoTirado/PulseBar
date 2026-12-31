using System.Globalization;
using System.Runtime.InteropServices;

namespace Pulsebar.Bar;

internal static partial class WindowsClock
{
    private const uint ShortTimePattern = 0x79;
    private const int MaximumLength = 80;

    private static readonly CultureInfo Spanish = CultureInfo.GetCultureInfo("es");

    public static string Read()
    {
        GetLocalTime(out var now);

        return Format(now, FindShortTimePattern());
    }

    public static string Format(SystemTime now, string? timePattern)
    {
        var date = new DateTime(now.Year, now.Month, now.Day)
            .ToString("ddd d MMM", Spanish)
            .Replace(".", string.Empty, StringComparison.Ordinal);

        return $"{date}  {FormatTime(now, timePattern)}";
    }

    private static unsafe string? FindShortTimePattern()
    {
        var buffer = stackalloc char[MaximumLength];

        return GetLocaleInfoEx(null, ShortTimePattern, buffer, MaximumLength) > 0 ? new string(buffer) : null;
    }

    private static unsafe string FormatTime(SystemTime now, string? pattern)
    {
        var buffer = stackalloc char[MaximumLength];

        return pattern is not null && GetTimeFormatEx(null, 0, now, pattern, buffer, MaximumLength) > 0
            ? new string(buffer)
            : $"{now.Hour:00}:{now.Minute:00}";
    }

    [LibraryImport("kernel32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial void GetLocalTime(out SystemTime time);

    [LibraryImport("kernel32.dll", StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static unsafe partial int GetLocaleInfoEx(string? locale, uint type, char* data, int length);

    [LibraryImport("kernel32.dll", StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static unsafe partial int GetTimeFormatEx(
        string? locale,
        uint flags,
        in SystemTime time,
        string format,
        char* text,
        int length);
}
