using System.Windows.Media;

namespace Pulsebar.Bar.Tests;

public class WindowsThemeTests
{
    private static readonly byte[] Palette = [.. Enumerable.Range(0, 32).Select(value => (byte)value)];

    [Theory]
    [InlineData(1, 1, true, true)]
    [InlineData(0, 0, false, false)]
    [InlineData(null, null, true, true)]
    [InlineData("0", "0", true, true)]
    public void TheThemeComesFromTheSettingsOrTheDefaultsOfWindows(
        object? usesLight,
        object? isTranslucent,
        bool expectedLight,
        bool expectedTranslucent)
    {
        var theme = WindowsTheme.Create(usesLight, isTranslucent, 0, Palette);

        Assert.Equal(new WindowsTheme(expectedLight, expectedTranslucent, Accent: null), theme);
    }

    [Fact]
    public void TheAccentColorIsUsedOnlyWhenWindowsShowsItOnADarkTaskbar()
    {
        Assert.Equal(Color.FromRgb(20, 21, 22), WindowsTheme.Create(0, 1, 1, Palette).Accent);
        Assert.Null(WindowsTheme.Create(0, 1, 0, Palette).Accent);
        Assert.Null(WindowsTheme.Create(1, 1, 1, Palette).Accent);
    }

    [Fact]
    public void AnInvalidPaletteIsIgnored()
    {
        Assert.Null(WindowsTheme.Create(0, 1, 1, Palette[..22]).Accent);
        Assert.Null(WindowsTheme.Create(0, 1, 1, "red").Accent);
        Assert.Null(WindowsTheme.Create(0, 1, 1, null).Accent);
    }
}
