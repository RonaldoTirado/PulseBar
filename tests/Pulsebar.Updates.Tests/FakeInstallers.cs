namespace Pulsebar.Updates.Tests;

internal sealed class FakeInstallers : IInstallerSource
{
    public byte[] Content { get; set; } = [];

    public Exception? Failure { get; set; }

    public int DownloadCount { get; private set; }

    public async Task DownloadAsync(Release release, Stream destination, CancellationToken stopping)
    {
        DownloadCount++;
        await destination.WriteAsync(Content, stopping);

        if (Failure is not null)
        {
            throw Failure;
        }
    }
}
