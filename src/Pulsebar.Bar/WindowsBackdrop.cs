using System.Runtime.InteropServices;
using System.Windows.Media;

namespace Pulsebar.Bar;

internal sealed partial class WindowsBackdrop : IBackdrop
{
    private const int AccentPolicyAttribute = 19;
    private const int CornerAttribute = 33;
    private const int DisabledState = 0;
    private const int BlurredState = 4;
    private const int SquareCorners = 1;
    private const int SmallRoundedCorners = 3;
    private const uint TintOpacity = 0xCC;

    public bool TryBlur(nint window, Color tint, bool isRounded)
    {
        SetCorners(window, isRounded ? SmallRoundedCorners : SquareCorners);

        var color = (TintOpacity << 24) | ((uint)tint.B << 16) | ((uint)tint.G << 8) | tint.R;

        return SetAccent(window, new AccentPolicy { State = BlurredState, Color = color });
    }

    public void Remove(nint window)
    {
        SetAccent(window, new AccentPolicy { State = DisabledState });
        SetCorners(window, SquareCorners);
    }

    private static unsafe bool SetAccent(nint window, AccentPolicy policy)
    {
        var data = new CompositionData
        {
            Attribute = AccentPolicyAttribute,
            Value = (nint)(&policy),
            Size = sizeof(AccentPolicy),
        };

        try
        {
            return SetWindowCompositionAttribute(window, ref data);
        }
        catch (EntryPointNotFoundException)
        {
            return false;
        }
    }

    private static void SetCorners(nint window, int corners)
    {
        _ = DwmSetWindowAttribute(window, CornerAttribute, ref corners, sizeof(int));
    }

    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetWindowCompositionAttribute(nint window, ref CompositionData data);

    [LibraryImport("dwmapi.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial int DwmSetWindowAttribute(nint window, int attribute, ref int value, int size);

    [StructLayout(LayoutKind.Sequential)]
    private struct AccentPolicy
    {
        public int State;
        public int Flags;
        public uint Color;
        public int Animation;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct CompositionData
    {
        public int Attribute;
        public nint Value;
        public nint Size;
    }
}
