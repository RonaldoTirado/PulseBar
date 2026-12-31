using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;

namespace Pulsebar.Bar.Tests;

public class ActiveWindowTests
{
    private const int InvisibleBorder = 24;

    private static readonly Bounds Screen = new(0, 0, 1920, 1080);

    [Fact]
    public void ANormalWindowIsCenteredWithoutChangingItsSize()
    {
        var (isMoved, before, after, area) = RunWithWindow(window => { });

        Assert.True(isMoved);
        Assert.Equal((before.Width, before.Height), (after.Width, after.Height));
        Assert.Equal(area.Left + area.Right, after.Left + after.Right, tolerance: 2);
        Assert.Equal(area.Top + area.Bottom, after.Top + after.Bottom, tolerance: InvisibleBorder);
    }

    [Fact]
    public void AMaximizedWindowStaysInItsPlace()
    {
        AssertUntouched(window => window.WindowState = WindowState.Maximized);
    }

    [Fact]
    public void AFullScreenWindowStaysInItsPlace()
    {
        AssertUntouched(window =>
        {
            window.WindowStyle = WindowStyle.None;
            window.ResizeMode = ResizeMode.NoResize;
            window.Left = 0;
            window.Top = 0;
            window.Width = SystemParameters.PrimaryScreenWidth;
            window.Height = SystemParameters.PrimaryScreenHeight;
        });
    }

    [Fact]
    public void AWindowThatNeverTakesTheFocusStaysInItsPlace()
    {
        AssertUntouched(window => OverlayWindow.SetClicksThrough(GetHandle(window), isEnabled: true));
    }

    [Fact]
    public void AHiddenOrMissingWindowIsIgnored()
    {
        AssertUntouched(window => window.Hide());
        Assert.False(ActiveWindow.TryCenter(0));
    }

    [Fact]
    public void TheInvisibleBordersDoNotShiftTheCenter()
    {
        var window = new Bounds(100, 100, 914, 707);
        var frame = new Bounds(107, 100, 907, 700);

        Assert.Equal(
            new ScreenPoint(553, 240),
            ActiveWindow.FindCenteredCorner(window, frame, new Bounds(0, 40, 1920, 1040)));
    }

    [Fact]
    public void AWindowLargerThanTheDesktopKeepsItsTitleInView()
    {
        var window = new Bounds(300, 300, 2500, 1500);

        Assert.Equal(new ScreenPoint(0, 40), ActiveWindow.FindCenteredCorner(window, window, new Bounds(0, 40, 1920, 1040)));
    }

    [Theory]
    [InlineData(0x00C00000, 0, false)]
    [InlineData(0, 0, false)]
    [InlineData(0x00C00000, 0x80, false)]
    [InlineData(0x00800000, 0x80, true)]
    [InlineData(0, 0x80, true)]
    [InlineData(0x00C00000, 0x08000000, true)]
    public void TaskbarPanelsAreToldApartFromNormalWindows(int style, int extendedStyle, bool expected)
    {
        Assert.Equal(expected, ActiveWindow.IsPanel(style, extendedStyle));
    }

    [Fact]
    public void OnlyAWindowOverTheWholeMonitorIsFullScreen()
    {
        Assert.True(ActiveWindow.Covers(Screen, Screen));
        Assert.True(ActiveWindow.Covers(new Bounds(-8, -8, 1928, 1088), Screen));
        Assert.False(ActiveWindow.Covers(Screen with { Bottom = 1040 }, Screen));
        Assert.False(ActiveWindow.Covers(Screen, new Bounds(1920, 0, 3840, 1080)));
    }

    private static void AssertUntouched(Action<Window> prepare)
    {
        var (isMoved, before, after, _) = RunWithWindow(prepare);

        Assert.False(isMoved);
        Assert.Equal(before, after);
    }

    private static (bool IsMoved, Bounds Before, Bounds After, Bounds Area) RunWithWindow(Action<Window> prepare)
    {
        return StaThread.Run(() =>
        {
            var window = new Window
            {
                Left = 10,
                Top = 10,
                Width = 300,
                Height = 200,
                ShowActivated = false,
                ShowInTaskbar = false,
            };
            window.Show();

            try
            {
                prepare(window);
                FinishPendingWork(window);
                var handle = GetHandle(window);
                var before = OverlayWindow.GetBounds(handle)!.Value;
                var isMoved = ActiveWindow.TryCenter(handle);
                FinishPendingWork(window);

                return (isMoved, before, OverlayWindow.GetBounds(handle)!.Value, MonitorList.FindFor(handle)!.FreeArea);
            }
            finally
            {
                window.Close();
            }
        });
    }

    private static nint GetHandle(Window window)
    {
        return new WindowInteropHelper(window).Handle;
    }

    private static void FinishPendingWork(Window window)
    {
        window.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
    }
}
