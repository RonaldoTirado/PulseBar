using System.Security.Cryptography;

namespace Pulsebar.Updates.Tests;

public sealed class InstallerStoreTests : IDisposable
{
    private static readonly byte[] Content = [.. Enumerable.Range(0, 200_000).Select(value => (byte)value)];
    private static readonly Release Release = CreateRelease(new Version(1, 14, 0), Content);

    private readonly string _directory = Directory.CreateTempSubdirectory("pulsebar-tests-").FullName;
    private readonly string _path;
    private readonly FakeInstallers _source = new() { Content = Content };
    private readonly InstallerStore _store;

    public InstallerStoreTests()
    {
        _path = Path.Combine(_directory, "profile", "pulsebar-setup.exe");
        _store = new InstallerStore(_path, _source);
    }

    public void Dispose()
    {
        _store.Dispose();
        Directory.Delete(_directory, recursive: true);
    }

    [Fact]
    public async Task AMatchingInstallerIsReady()
    {
        var installer = await PrepareAsync(Release);

        Assert.Equal(_path, installer.Path);
        Assert.Equal(Release, installer.Release);
        Assert.Equal(Content, await File.ReadAllBytesAsync(_path, TestContext.Current.CancellationToken));
        Assert.True(await installer.IsIntactAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task NobodyCanChangeAPreparedInstaller()
    {
        await PrepareAsync(Release);

        Assert.Throws<IOException>(() => File.WriteAllText(_path, "other"));
        Assert.Throws<IOException>(() => File.Delete(_path));
        Assert.Throws<IOException>(() => File.Move(_path, $"{_path}.old"));
        Assert.Throws<IOException>(() => Directory.Move(Path.GetDirectoryName(_path)!, Path.Combine(_directory, "other")));
    }

    [Fact]
    public async Task ADifferentInstallerIsRejectedAndDeleted()
    {
        var changed = Content.ToArray();
        changed[^1]++;

        foreach (var content in new[] { changed, Content[..^1], [] })
        {
            _source.Content = content;

            await Assert.ThrowsAsync<InvalidDataException>(() => PrepareAsync(Release));
            Assert.False(File.Exists(_path));
        }
    }

    [Fact]
    public async Task AnInterruptedDownloadLeavesNothing()
    {
        _source.Failure = new IOException();

        await Assert.ThrowsAsync<IOException>(() => PrepareAsync(Release));

        Assert.False(File.Exists(_path));
    }

    [Fact]
    public async Task AnInstallerAlreadyDownloadedIsUsedAgain()
    {
        await PrepareAsync(Release);
        _store.Dispose();

        await PrepareAsync(Release);

        Assert.Equal(1, _source.DownloadCount);
    }

    [Fact]
    public async Task AnInstallerChangedWhileItWasNotLockedIsDownloadedAgain()
    {
        await PrepareAsync(Release);
        _store.Dispose();
        var changed = Content.ToArray();
        changed[0]++;
        await File.WriteAllBytesAsync(_path, changed, TestContext.Current.CancellationToken);

        await PrepareAsync(Release);

        Assert.Equal(2, _source.DownloadCount);
        _store.Dispose();
        Assert.Equal(Content, await File.ReadAllBytesAsync(_path, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ANewerInstallerReplacesThePreviousOne()
    {
        await PrepareAsync(Release);
        byte[] newer = [1, 2, 3];
        _source.Content = newer;

        var installer = await PrepareAsync(CreateRelease(new Version(1, 15, 0), newer));

        Assert.Equal(new Version(1, 15, 0), installer.Release.Version);
        Assert.Equal(newer, await File.ReadAllBytesAsync(_path, TestContext.Current.CancellationToken));
        Assert.Single(Directory.GetFiles(Path.GetDirectoryName(_path)!));
    }

    [Fact]
    public async Task ClearingDeletesOnlyTheInstaller()
    {
        _store.Clear();
        await PrepareAsync(Release);
        var settings = Path.Combine(Path.GetDirectoryName(_path)!, "settings.json");
        await File.WriteAllTextAsync(settings, "{}", TestContext.Current.CancellationToken);

        _store.Clear();

        Assert.Equal([settings], Directory.GetFiles(Path.GetDirectoryName(_path)!));
    }

    private static Release CreateRelease(Version version, byte[] content)
    {
        return new Release(version, content.Length, Convert.ToHexStringLower(SHA256.HashData(content)));
    }

    private Task<Installer> PrepareAsync(Release release)
    {
        return _store.PrepareAsync(release, TestContext.Current.CancellationToken);
    }
}
