using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Pulsebar.Taskbar.Tests;

public sealed class TaskbarLibraryTests : IDisposable
{
    private const string Background = "Panel.Background";
    private const string Opacity = "UIElement.Opacity";
    private const int InvalidArgument = unchecked((int)0x80070057);
    private const int AccessDenied = unchecked((int)0x80070005);
    private const int Busy = unchecked((int)0x800700AA);
    private const int ClassNotAvailable = unchecked((int)0x80040111);

    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan ShortWait = TimeSpan.FromMilliseconds(300);
    private static readonly Guid SessionClass = new("2F7C1B64-9A3E-4D58-B107-6CE4528D3A91");

    private readonly EventWaitHandle _applied = CreateAppliedEvent(Environment.ProcessId);

    public void Dispose()
    {
        Apply(new FakeExplorer(), "normal");
        _applied.Dispose();
    }

    [Fact]
    public void TransparentHidesOnlyTheTaskbarBackground()
    {
        var explorer = new FakeExplorer();

        Apply(explorer, "transparent");

        AssertHidden(explorer);
        Assert.Equal(2, explorer.Changes.Count);
    }

    [Fact]
    public void BlackAlsoPaintsWhatIsBehindTheBackground()
    {
        var explorer = new FakeExplorer();

        Apply(explorer, "black");

        AssertHidden(explorer);
        Assert.Equal("#FF000000", explorer.Changes[(FakeExplorer.Panel, Background)]);
        Assert.Equal(3, explorer.Changes.Count);
    }

    [Fact]
    public void NormalRemovesEveryChangeAndStopsWatching()
    {
        var explorer = new FakeExplorer();
        var black = Apply(explorer, "black");

        var normal = Apply(explorer, "normal");

        Assert.False(normal.IsAdvised);
        Assert.False(black.IsAdvised);
        Assert.Empty(explorer.Changes);
    }

    [Fact]
    public void AnotherBackgroundIsAcceptedOnlyAfterTheNormalOne()
    {
        var explorer = new FakeExplorer();
        var black = Apply(explorer, "black");

        Assert.Equal(Busy, Connect(new FakeConnection(explorer, $"transparent|{Environment.ProcessId}")));
        Assert.True(black.IsAdvised);
        Assert.Equal("#FF000000", explorer.Changes[(FakeExplorer.Panel, Background)]);

        Apply(explorer, "normal");
        var transparent = Apply(explorer, "transparent");

        Assert.True(transparent.IsAdvised);
        Assert.False(explorer.Changes.ContainsKey((FakeExplorer.Panel, Background)));
        AssertHidden(explorer);
    }

    [Fact]
    public void ATaskbarThatAppearsLaterIsAlsoChanged()
    {
        var explorer = new FakeExplorer();
        var connection = Apply(explorer, "black");

        connection.Show(FakeExplorer.CreateTaskbar(20));

        Assert.Equal("#FF000000", explorer.Changes[(20 + FakeExplorer.Panel, Background)]);
        Assert.Equal("0", explorer.Changes[(20 + FakeExplorer.Fill, Opacity)]);
        Assert.Equal(6, explorer.Changes.Count);
    }

    [Theory]
    [InlineData("transparent")]
    [InlineData("black")]
    public void TheNormalBackgroundReturnsWhenPulseBarDies(string background)
    {
        var explorer = new FakeExplorer();
        using var host = StartHost();
        using var applied = CreateAppliedEvent(host.Id);
        var connection = new FakeConnection(explorer, $"{background}|{host.Id}");
        Assert.Equal(0, Connect(connection));
        Assert.True(applied.WaitOne(Limit));
        AssertHidden(explorer);

        host.Kill();

        WaitUntil(() => explorer.Changes.IsEmpty && !connection.IsAdvised);
    }

    [Theory]
    [InlineData("")]
    [InlineData("black")]
    [InlineData("black|")]
    [InlineData("Black|{0}")]
    [InlineData("red|{0}")]
    [InlineData("#FF000000|{0}")]
    [InlineData(" black|{0}")]
    [InlineData("black|{0} ")]
    [InlineData("black|{0}|1")]
    [InlineData("black|-{0}")]
    [InlineData("black|0")]
    [InlineData("black|0x10")]
    [InlineData("black|4294967296")]
    [InlineData("black|99999999999999999999")]
    public void AnUnexpectedCommandIsRejected(string command)
    {
        var data = command.Replace("{0}", $"{Environment.ProcessId}", StringComparison.Ordinal);

        AssertRejected(InvalidArgument, data);
    }

    [Fact]
    public void ACommandFromAProcessThatDoesNotExistIsRejected()
    {
        AssertRejected(AccessDenied, "black|4294967295");
    }

    [Fact]
    public void ACommandFromAProcessThatIsNotWaitingIsRejected()
    {
        using var host = StartHost();

        AssertRejected(AccessDenied, $"black|{host.Id}");

        host.Kill();
    }

    [Fact]
    public void NothingIsHiddenWhenTheBlackCannotBePainted()
    {
        var explorer = new FakeExplorer { RejectsBrushes = true };

        var connection = new FakeConnection(explorer, $"black|{Environment.ProcessId}");
        Assert.Equal(0, Connect(connection));

        WaitUntil(() => connection.WasAdvised);
        Assert.False(_applied.WaitOne(ShortWait));
        Assert.Empty(explorer.Changes);
    }

    [Fact]
    public void AMissingTaskbarBackgroundIsNotReportedAsApplied()
    {
        var explorer = new FakeExplorer { HasTaskbar = false };

        var connection = new FakeConnection(explorer, $"transparent|{Environment.ProcessId}");
        Assert.Equal(0, Connect(connection));

        WaitUntil(() => connection.WasAdvised);
        Assert.False(_applied.WaitOne(ShortWait));
        Assert.Empty(explorer.Changes);
    }

    [Fact]
    public void OnlyItsOwnClassIsServed()
    {
        Assert.Equal(ClassNotAvailable, DllGetClassObject(Guid.NewGuid(), typeof(IClassFactory).GUID, out var factory));
        Assert.Null(factory);
    }

    private static void AssertHidden(FakeExplorer explorer)
    {
        Assert.Equal("0", explorer.Changes[(FakeExplorer.Fill, Opacity)]);
        WaitUntil(() => explorer.Changes.GetValueOrDefault((FakeExplorer.Stroke, Opacity)) == "0");
    }

    private static void AssertRejected(int error, string data)
    {
        var explorer = new FakeExplorer();
        var connection = new FakeConnection(explorer, data);

        Assert.Equal(error, Connect(connection));
        Assert.False(connection.WasAdvised);
        Assert.Empty(explorer.Changes);
    }

    private FakeConnection Apply(FakeExplorer explorer, string background)
    {
        var connection = new FakeConnection(explorer, $"{background}|{Environment.ProcessId}");

        Assert.Equal(0, Connect(connection));
        Assert.True(_applied.WaitOne(Limit));

        return connection;
    }

    private static int Connect(FakeConnection connection)
    {
        Marshal.ThrowExceptionForHR(DllGetClassObject(SessionClass, typeof(IClassFactory).GUID, out var factory));
        Marshal.ThrowExceptionForHR(
            ((IClassFactory)factory!).CreateInstance(0, typeof(IObjectWithSite).GUID, out var session));

        return ((IObjectWithSite)session!).SetSite(connection);
    }

    private static Process StartHost()
    {
        return Process.Start(new ProcessStartInfo("cmd.exe") { RedirectStandardInput = true, CreateNoWindow = true })!;
    }

    private static EventWaitHandle CreateAppliedEvent(int processId)
    {
        return new EventWaitHandle(false, EventResetMode.AutoReset, $@"Local\Pulsebar.Taskbar.Applied.{processId}");
    }

    private static void WaitUntil(Func<bool> condition)
    {
        Assert.True(SpinWait.SpinUntil(condition, Limit));
    }

    [DllImport("Pulsebar.Taskbar.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.AssemblyDirectory)]
    private static extern int DllGetClassObject(
        in Guid type,
        in Guid id,
        [MarshalAs(UnmanagedType.IUnknown)] out object? result);
}
