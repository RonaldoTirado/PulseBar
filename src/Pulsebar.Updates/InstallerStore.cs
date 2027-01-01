namespace Pulsebar.Updates;

public sealed class InstallerStore(string path, IInstallerSource source) : IInstallerStore, IDisposable
{
    private readonly string _path = Path.GetFullPath(path);
    private Installer? _prepared;

    public static InstallerStore ForCurrentUser(IInstallerSource source)
    {
        var localData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        return new InstallerStore(Path.Combine(localData, "PulseBar", "pulsebar-setup.exe"), source);
    }

    public async Task<Installer> PrepareAsync(Release release, CancellationToken stopping)
    {
        Dispose();
        _prepared = await OpenDownloadedAsync(release, stopping).ConfigureAwait(false)
            ?? await DownloadAsync(release, stopping).ConfigureAwait(false);

        return _prepared;
    }

    public void Clear()
    {
        Dispose();

        if (File.Exists(_path))
        {
            File.Delete(_path);
        }
    }

    public void Dispose()
    {
        _prepared?.Dispose();
        _prepared = null;
    }

    private async Task<Installer?> OpenDownloadedAsync(Release release, CancellationToken stopping)
    {
        return File.Exists(_path)
            ? await Installer.OpenAsync(_path, release, stopping).ConfigureAwait(false)
            : null;
    }

    private async Task<Installer> DownloadAsync(Release release, CancellationToken stopping)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);

        try
        {
            await WriteAsync(release, stopping).ConfigureAwait(false);

            return await Installer.OpenAsync(_path, release, stopping).ConfigureAwait(false)
                ?? throw new InvalidDataException("The installer does not match the size and hash of the release.");
        }
        catch
        {
            DeleteRejected();
            throw;
        }
    }

    private async Task WriteAsync(Release release, CancellationToken stopping)
    {
        var file = new FileStream(_path, new FileStreamOptions
        {
            Mode = FileMode.Create,
            Access = FileAccess.Write,
            Share = FileShare.None,
            Options = FileOptions.Asynchronous,
            PreallocationSize = release.InstallerBytes,
        });

        await using (file.ConfigureAwait(false))
        {
            await source.DownloadAsync(release, file, stopping).ConfigureAwait(false);
        }
    }

    private void DeleteRejected()
    {
        try
        {
            File.Delete(_path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
        }
    }
}
