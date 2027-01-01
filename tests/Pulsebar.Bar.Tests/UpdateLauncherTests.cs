using System.ComponentModel;
using System.IO;
using Pulsebar.Events;
using Pulsebar.Updates;

namespace Pulsebar.Bar.Tests;

public sealed class UpdateLauncherTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("pulsebar-tests-").FullName;
    private readonly string _path;
    private readonly FakeEventWriter _writer = new();
    private readonly InstallerStore _store;
    private readonly List<string> _opened = [];
    private readonly UpdateLauncher _launcher;
    private Action _opening = () => { };

    public UpdateLauncherTests()
    {
        _path = Path.Combine(_directory, "pulsebar-setup.exe");
        _store = new InstallerStore(_path, new FakeInstallers());
        _launcher = new UpdateLauncher(
            path =>
            {
                _opened.Add(path);
                _opening();
            },
            new EventReporter(_writer, TimeProvider.System));
    }

    public void Dispose()
    {
        _store.Dispose();
        Directory.Delete(_directory, recursive: true);
    }

    [Fact]
    public async Task TheInstallerStaysLockedWhileItOpens()
    {
        var installer = await PrepareAsync();
        Exception? failure = null;
        _opening = () =>
        {
            _store.Dispose();
            failure = Record.Exception(() => File.WriteAllText(_path, "other"));
        };

        await _launcher.LaunchAsync(installer);

        Assert.Equal([_path], _opened);
        Assert.IsType<IOException>(failure);
        Assert.Empty(_writer.Ids);
    }

    [Fact]
    public async Task AnInstallerChangedAfterTheOfferIsNotOpened()
    {
        var installer = await PrepareAsync();
        var path = installer.Path;
        _store.Dispose();
        await File.WriteAllBytesAsync(path, [3, 2, 1], TestContext.Current.CancellationToken);

        await _launcher.LaunchAsync(installer);

        Assert.Empty(_opened);
        Assert.Equal([410], _writer.Ids);
    }

    [Fact]
    public async Task AMissingInstallerIsReported()
    {
        var installer = await PrepareAsync();
        _store.Clear();

        await _launcher.LaunchAsync(installer);

        Assert.Empty(_opened);
        Assert.Equal([410], _writer.Ids);
    }

    [Theory]
    [InlineData(1223, false)]
    [InlineData(5, true)]
    public async Task OnlyAFailureThatTheUserDidNotChooseIsReported(int error, bool isReported)
    {
        var installer = await PrepareAsync();
        _opening = () => throw new Win32Exception(error);

        await _launcher.LaunchAsync(installer);

        Assert.Equal(isReported ? [410] : [], _writer.Ids);
    }

    [Fact]
    public async Task ItOpensOnlyOnceWhileWindowsAsksForPermission()
    {
        var installer = await PrepareAsync();
        using var answer = new ManualResetEventSlim();
        _opening = () => answer.Wait(TimeSpan.FromSeconds(10));

        var first = _launcher.LaunchAsync(installer);
        var second = _launcher.LaunchAsync(installer);
        answer.Set();
        await Task.WhenAll(first, second);
        Assert.Single(_opened);

        await _launcher.LaunchAsync(installer);
        Assert.Equal(2, _opened.Count);
    }

    private Task<Installer> PrepareAsync()
    {
        var release = new Release(new Version(1, 14, 0), FakeInstallers.Content.Length, FakeInstallers.Hash);

        return _store.PrepareAsync(release, TestContext.Current.CancellationToken);
    }
}
