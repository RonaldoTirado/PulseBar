using System.Windows.Media;
using Pulsebar.Core.Settings;

namespace Pulsebar.Bar.Tests;

public class BarLookTests
{
    private static readonly WindowsTheme Dark = new(IsLight: false, IsTranslucent: true, Accent: null);
    private static readonly WindowsTheme Light = Dark with { IsLight = true };

    [Theory]
    [InlineData(BarBackground.Black, TaskbarBackground.Transparent)]
    [InlineData(BarBackground.SameAsTaskbar, TaskbarBackground.Black)]
    public void BlackIsSolidWithLightTextInAnyTheme(BarBackground background, TaskbarBackground taskbar)
    {
        var expected = new BarLook(Colors.Black, 1, IsBlurred: false, HasDarkText: false);

        Assert.Equal(expected, BarLook.Create(background, taskbar, Dark));
        Assert.Equal(expected, BarLook.Create(background, taskbar, Light));
    }

    [Theory]
    [InlineData(BarBackground.Transparent, TaskbarBackground.Black)]
    [InlineData(BarBackground.SameAsTaskbar, TaskbarBackground.Transparent)]
    public void TransparentHasNoBackgroundAndItsTextFollowsTheTheme(BarBackground background, TaskbarBackground taskbar)
    {
        var dark = BarLook.Create(background, taskbar, Dark);
        var light = BarLook.Create(background, taskbar, Light);

        Assert.Equal((0, false, false), (dark.Opacity, dark.IsBlurred, dark.HasDarkText));
        Assert.Equal((0, false, true), (light.Opacity, light.IsBlurred, light.HasDarkText));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ACopyFollowsTheThemeAndTheTransparencyOfWindows(bool isTranslucent)
    {
        var dark = Copy(Dark with { IsTranslucent = isTranslucent });
        var light = Copy(Light with { IsTranslucent = isTranslucent });

        Assert.Equal(new BarLook(Color.FromRgb(0x1C, 0x1C, 0x1C), 1, isTranslucent, HasDarkText: false), dark);
        Assert.Equal(new BarLook(Color.FromRgb(0xEE, 0xEE, 0xEE), 1, isTranslucent, HasDarkText: true), light);
    }

    [Fact]
    public void ACopyUsesTheAccentColor()
    {
        Assert.Equal(Colors.Navy, Copy(Dark with { Accent = Colors.Navy }).Color);
    }

    [Theory]
    [InlineData(0x9E, 0x09, 0x12)]
    [InlineData(0xFF, 0xD7, 0x00)]
    [InlineData(0xFF, 0xFF, 0xFF)]
    [InlineData(0x00, 0x3E, 0x92)]
    public void TheAccentColorIsDarkEnoughToReadEveryText(byte red, byte green, byte blue)
    {
        var background = Copy(Dark with { Accent = Color.FromRgb(red, green, blue) }).Color;

        Assert.All(
            BarWindowTests.ReadPalette("lighttext"),
            color => Assert.True(BarWindowTests.GetContrast(color, background) >= 4.5, $"{color} {background}"));
    }

    private static BarLook Copy(WindowsTheme theme)
    {
        return BarLook.Create(BarBackground.SameAsTaskbar, TaskbarBackground.Normal, theme);
    }
}
