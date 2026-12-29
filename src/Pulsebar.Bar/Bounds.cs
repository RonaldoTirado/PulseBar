using System.Runtime.InteropServices;

namespace Pulsebar.Bar;

[StructLayout(LayoutKind.Sequential)]
internal readonly record struct Bounds(int Left, int Top, int Right, int Bottom)
{
    public int Width => Right - Left;

    public int Height => Bottom - Top;
}
