namespace Pulsebar.Updates;

public interface IInstallerStore
{
    Task<Installer> PrepareAsync(Release release, CancellationToken stopping);

    void Clear();
}
