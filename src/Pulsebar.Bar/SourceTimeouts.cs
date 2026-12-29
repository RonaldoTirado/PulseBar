namespace Pulsebar.Bar;

internal sealed record SourceTimeouts(TimeSpan Open, TimeSpan Read, TimeSpan Reopen)
{
    public static SourceTimeouts Default { get; } = new(
        Open: TimeSpan.FromSeconds(15),
        Read: TimeSpan.FromSeconds(2),
        Reopen: TimeSpan.FromSeconds(30));
}
