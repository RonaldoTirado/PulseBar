using System.Security.Cryptography;

namespace Pulsebar.Updates;

public sealed class Installer : IDisposable
{
    private readonly FileStream _lock;

    private Installer(Release release, FileStream locked)
    {
        Release = release;
        Path = locked.Name;
        _lock = locked;
    }

    public Release Release { get; }

    public string Path { get; }

    public static async Task<Installer?> OpenAsync(string path, Release release, CancellationToken stopping)
    {
        var installer = new Installer(release, new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read));

        try
        {
            if (await installer.IsIntactAsync(stopping).ConfigureAwait(false))
            {
                return installer;
            }
        }
        catch
        {
            installer.Dispose();
            throw;
        }

        installer.Dispose();

        return null;
    }

    private async Task<bool> IsIntactAsync(CancellationToken stopping)
    {
        if (_lock.Length != Release.InstallerBytes)
        {
            return false;
        }

        _lock.Position = 0;
        var hash = await SHA256.HashDataAsync(_lock, stopping).ConfigureAwait(false);

        return Convert.ToHexStringLower(hash) == Release.InstallerSha256;
    }

    public void Dispose()
    {
        _lock.Dispose();
    }
}
