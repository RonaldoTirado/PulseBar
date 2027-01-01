namespace Pulsebar.Updates;

public interface IReleaseSource
{
    Task<Release> ReadLatestAsync(CancellationToken stopping);
}
