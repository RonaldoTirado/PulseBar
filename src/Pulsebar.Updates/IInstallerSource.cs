namespace Pulsebar.Updates;

public interface IInstallerSource
{
    Task DownloadAsync(Release release, Stream destination, CancellationToken stopping);
}
