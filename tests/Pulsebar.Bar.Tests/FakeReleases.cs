using Pulsebar.Updates;

namespace Pulsebar.Bar.Tests;

internal sealed class FakeReleases : IReleaseSource
{
    public Version Latest { get; set; } = new(1, 14, 0);

    public Exception? Failure { get; set; }

    public int ReadCount { get; private set; }

    public Task<Release> ReadLatestAsync(CancellationToken stopping)
    {
        ReadCount++;

        return Failure is null
            ? Task.FromResult(new Release(Latest, FakeInstallers.Content.Length, FakeInstallers.Hash))
            : Task.FromException<Release>(Failure);
    }
}
