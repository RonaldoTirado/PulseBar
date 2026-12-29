using Microsoft.Win32;
using Pulsebar.Events;

namespace Pulsebar.Bar.Tests;

public sealed class WindowsStartupTests : IDisposable
{
    private const string Executable = @"C:\Program Files\pulsebar\Pulsebar.Bar.exe";

    private readonly string _root = $@"Software\pulsebar-tests-{Guid.NewGuid():N}";
    private readonly FakeEventWriter _writer = new();
    private readonly WindowsStartup _startup;

    public WindowsStartupTests()
    {
        _startup = Create(Executable);
    }

    public void Dispose()
    {
        Registry.CurrentUser.DeleteSubKeyTree(_root, throwOnMissingSubKey: false);
    }

    [Fact]
    public void ItCanBeEnabledAndDisabled()
    {
        Assert.False(_startup.IsEnabled());

        Assert.True(_startup.TrySet(isEnabled: true));
        Assert.True(_startup.IsEnabled());
        Assert.Equal($"\"{Executable}\"", ReadCommand());

        Assert.True(_startup.TrySet(isEnabled: false));
        Assert.False(_startup.IsEnabled());
        Assert.Null(ReadCommand());
    }

    [Fact]
    public void DisablingItTwiceIsNotAFailure()
    {
        Assert.True(_startup.TrySet(isEnabled: false));
        Assert.True(_startup.TrySet(isEnabled: false));
        Assert.Empty(_writer.Ids);
    }

    [Theory]
    [InlineData(2, true)]
    [InlineData(3, false)]
    [InlineData(6, true)]
    [InlineData(7, false)]
    public void TheChoiceMadeInWindowsIsRespectedAndCanBeChangedHere(byte state, bool isEnabled)
    {
        _startup.TrySet(isEnabled: true);
        using (var approval = Registry.CurrentUser.CreateSubKey($@"{_root}\Explorer\StartupApproved\Run"))
        {
            approval.SetValue("pulsebar", new byte[] { state, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 });
        }

        Assert.Equal(isEnabled, _startup.IsEnabled());

        _startup.TrySet(isEnabled: true);
        Assert.True(_startup.IsEnabled());
    }

    [Fact]
    public void AnEntryOfAnotherProgramIsNotTakenAsOwn()
    {
        Create(@"C:\old\Pulsebar.Bar.exe").TrySet(isEnabled: true);
        Assert.False(_startup.IsEnabled());

        _startup.TrySet(isEnabled: true);
        Assert.Equal($"\"{Executable}\"", ReadCommand());
    }

    [Fact]
    public void ARegistryFailureIsReported()
    {
        using (var root = Registry.CurrentUser.CreateSubKey(_root, writable: true, RegistryOptions.Volatile))
        {
            root.SetValue("value", 1);
        }

        Assert.False(_startup.TrySet(isEnabled: true));
        Assert.Equal(404, Assert.Single(_writer.Ids));
    }

    private WindowsStartup Create(string executable)
    {
        return new WindowsStartup(_root, executable, new EventReporter(_writer, TimeProvider.System));
    }

    private object? ReadCommand()
    {
        using var run = Registry.CurrentUser.OpenSubKey($@"{_root}\Run");

        return run?.GetValue("pulsebar");
    }
}
