using System.Windows.Media;
using Pulsebar.Core.Settings;

namespace Pulsebar.Bar;

internal sealed record BarLook(Color Color, double Opacity, bool IsBlurred, bool HasDarkText)
{
    private const float MaximumAccentLuminance = 0.033f;

    private static readonly Color DarkColor = Color.FromRgb(0x1C, 0x1C, 0x1C);
    private static readonly Color LightColor = Color.FromRgb(0xEE, 0xEE, 0xEE);
    private static readonly BarLook Black = new(Colors.Black, Opacity: 1, IsBlurred: false, HasDarkText: false);

    public static BarLook Create(BarBackground background, TaskbarBackground taskbar, WindowsTheme theme)
    {
        return (background, taskbar) switch
        {
            (BarBackground.Black, _) or (BarBackground.SameAsTaskbar, TaskbarBackground.Black) => Black,
            (BarBackground.SameAsTaskbar, TaskbarBackground.Normal) =>
                new BarLook(GetColor(theme), Opacity: 1, theme.IsTranslucent, theme.IsLight),
            _ => new BarLook(GetColor(theme with { Accent = null }), Opacity: 0, IsBlurred: false, theme.IsLight),
        };
    }

    private static Color GetColor(WindowsTheme theme)
    {
        return theme.Accent is { } accent ? Darken(accent) : theme.IsLight ? LightColor : DarkColor;
    }

    private static Color Darken(Color accent)
    {
        var luminance = (0.2126f * accent.ScR) + (0.7152f * accent.ScG) + (0.0722f * accent.ScB);

        if (luminance <= MaximumAccentLuminance)
        {
            return accent;
        }

        var share = MaximumAccentLuminance / luminance;
        var darker = Color.FromScRgb(1, accent.ScR * share, accent.ScG * share, accent.ScB * share);

        return Color.FromRgb(darker.R, darker.G, darker.B);
    }
}
