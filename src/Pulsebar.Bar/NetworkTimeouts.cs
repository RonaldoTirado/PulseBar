namespace Pulsebar.Bar;

internal sealed record NetworkTimeouts(TimeSpan First, TimeSpan Next)
{
    public static NetworkTimeouts Default { get; } = new(
        First: TimeSpan.FromSeconds(5),
        Next: TimeSpan.FromMilliseconds(500));
}
