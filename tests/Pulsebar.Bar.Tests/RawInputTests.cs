using System.Runtime.InteropServices;
using Pulsebar.Core.Centering;

namespace Pulsebar.Bar.Tests;

public class RawInputTests
{
    [Fact]
    public void TheSizeIsTheOneWindowsUses()
    {
        Assert.Equal(48, Marshal.SizeOf<RawInput>());
    }

    [Theory]
    [InlineData(0x10, 0, KeyInput.ShiftDown)]
    [InlineData(0x10, 1, KeyInput.ShiftUp)]
    [InlineData(0x10, 2, KeyInput.Other)]
    [InlineData(0x41, 0, KeyInput.Other)]
    [InlineData(0x41, 1, KeyInput.Other)]
    [InlineData(0xFF, 2, KeyInput.Other)]
    public void OnlyShiftIsToldApartFromTheOtherKeys(ushort key, ushort flags, KeyInput expected)
    {
        Assert.Equal(expected, new RawInput { Device = RawInput.Keyboard, Key = key, KeyFlags = flags }.Read());
    }

    [Theory]
    [InlineData(0, null)]
    [InlineData(0x1, KeyInput.Other)]
    [InlineData(0x2, null)]
    [InlineData(0x4, KeyInput.Other)]
    [InlineData(0x100, KeyInput.Other)]
    [InlineData(0x400, null)]
    public void OnlyClicksMatterFromTheMouse(ushort buttons, KeyInput? expected)
    {
        Assert.Equal(expected, new RawInput { Device = RawInput.Mouse, MouseButtons = buttons }.Read());
    }

    [Fact]
    public void AnyOtherDeviceIsIgnored()
    {
        Assert.Null(new RawInput { Device = 2, Key = 0x10 }.Read());
    }
}
