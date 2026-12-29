using System.Runtime.InteropServices;

namespace Pulsebar.Bar;

[StructLayout(LayoutKind.Sequential)]
internal readonly record struct Bounds(int Left, int Top, int Right, int Bottom)
{
    public int Width => Right - Left;

    public int Height => Bottom - Top;

    public bool Contains(ScreenPoint point)
    {
        return point.X >= Left && point.X < Right && point.Y >= Top && point.Y < Bottom;
    }
}
