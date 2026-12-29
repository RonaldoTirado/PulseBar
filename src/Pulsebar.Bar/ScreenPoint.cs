using System.Runtime.InteropServices;

namespace Pulsebar.Bar;

[StructLayout(LayoutKind.Sequential)]
internal readonly record struct ScreenPoint(int X, int Y);
