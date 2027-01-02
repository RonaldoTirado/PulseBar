using System.IO;
using System.Security;
using System.Windows.Media;
using Microsoft.Win32;

namespace Pulsebar.Bar;

internal sealed record WindowsTheme(bool IsLight, bool IsTranslucent, Color? Accent)
{
    private const string PersonalizePath = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
    private const string AccentPath = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Accent";
    private const int SecondDarkShade = 5 * 4;
    private const int ColorLength = 3;

    public static WindowsTheme Read()
    {
        try
        {
            using var personalize = Registry.CurrentUser.OpenSubKey(PersonalizePath);
            using var accent = Registry.CurrentUser.OpenSubKey(AccentPath);

            return Create(
                personalize?.GetValue("SystemUsesLightTheme"),
                personalize?.GetValue("EnableTransparency"),
                personalize?.GetValue("ColorPrevalence"),
                accent?.GetValue("AccentPalette"));
        }
        catch (Exception exception) when (exception is UnauthorizedAccessException or SecurityException or IOException)
        {
            return Create(null, null, null, null);
        }
    }

    public static WindowsTheme Create(object? usesLight, object? isTranslucent, object? usesAccent, object? palette)
    {
        var isLight = usesLight is not 0;
        var accent = !isLight && usesAccent is 1 ? ReadAccent(palette) : null;

        return new WindowsTheme(isLight, isTranslucent is not 0, accent);
    }

    private static Color? ReadAccent(object? palette)
    {
        return palette is byte[] { Length: >= SecondDarkShade + ColorLength } shades
            ? Color.FromRgb(shades[SecondDarkShade], shades[SecondDarkShade + 1], shades[SecondDarkShade + 2])
            : null;
    }
}
