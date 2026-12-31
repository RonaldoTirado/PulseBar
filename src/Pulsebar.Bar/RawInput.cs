using System.Runtime.InteropServices;
using Pulsebar.Core.Centering;

namespace Pulsebar.Bar;

[StructLayout(LayoutKind.Explicit, Size = 48)]
internal struct RawInput
{
    public const int Mouse = 0;
    public const int Keyboard = 1;

    private const ushort ShiftKey = 0x10;
    private const ushort Release = 1;
    private const ushort ExtendedKey = 2;
    private const ushort AnyButtonPress = 0x1 | 0x4 | 0x10 | 0x40 | 0x100;

    [FieldOffset(0)]
    public int Device;

    [FieldOffset(26)]
    public ushort KeyFlags;

    [FieldOffset(28)]
    public ushort MouseButtons;

    [FieldOffset(30)]
    public ushort Key;

    public readonly KeyInput? Read()
    {
        return Device switch
        {
            Keyboard => ReadKey(),
            Mouse when (MouseButtons & AnyButtonPress) != 0 => KeyInput.Other,
            _ => null,
        };
    }

    private readonly KeyInput ReadKey()
    {
        if (Key != ShiftKey || (KeyFlags & ExtendedKey) != 0)
        {
            return KeyInput.Other;
        }

        return (KeyFlags & Release) != 0 ? KeyInput.ShiftUp : KeyInput.ShiftDown;
    }
}
