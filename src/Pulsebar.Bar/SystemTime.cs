using System.Runtime.InteropServices;

namespace Pulsebar.Bar;

[StructLayout(LayoutKind.Sequential)]
internal readonly record struct SystemTime(
    ushort Year,
    ushort Month,
    ushort DayOfWeek,
    ushort Day,
    ushort Hour,
    ushort Minute,
    ushort Second,
    ushort Milliseconds);
