using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Pulsebar.Core.Levels;
using Pulsebar.Core.Settings;

namespace Pulsebar.Bar.Tests;

public partial class BarWindowTests
{
    private static readonly BarSegment[] Segments =
    [
        new("CPU", new BarValue("7%", Level.Normal), new BarValue("85°", Level.High), false),
        new("GTX 1050", null, null, true),
        new("UHD 630", new BarValue("99%", Level.Critical), null, false),
    ];

    private static readonly int[] ComponentCounts = [3, 1, 3, 2];

    [Fact]
    public void OnlyTheTextsOfEachStateAreVisible()
    {
        var texts = RunWithWindow(window => FindVisibleTexts(window).Select(text => text.Text).ToList());

        Assert.Equal(["CPU", "7%", "85°", "GTX 1050", "en reposo", "UHD 630", "99%"], texts);
    }

    [Fact]
    public void EachLevelHasItsOwnColor()
    {
        var colors = RunWithWindow(window => FindVisibleTexts(window)
            .ToDictionary(text => text.Text, text => ((SolidColorBrush)text.Foreground).Color));

        Assert.Equal(3, new[] { colors["7%"], colors["85°"], colors["99%"] }.Distinct().Count());
    }

    [Fact]
    public void TheWidthDoesNotDependOnTheNumbers()
    {
        var (narrow, wide) = RunWithWindow(window => (
            Measure(window, new BarValue("1%", Level.Normal), new BarValue("–", Level.Normal)),
            Measure(window, new BarValue("100%", Level.Critical), new BarValue("105°", Level.Critical))));

        Assert.Equal(narrow, wide);
    }

    [Fact]
    public void TheBarIsAsTallAsItsContent()
    {
        var (window, content) = RunWithWindow(window =>
            (window.ActualHeight, ((UIElement)window.Content).DesiredSize.Height));

        Assert.Equal(content, window, tolerance: 1);
    }

    [Fact]
    public void NewValuesNeverResizeTheBar()
    {
        var resizes = RunWithWindow(window =>
        {
            var count = 0;
            FinishPendingWork(window);
            window.SizeChanged += (_, _) => count++;

            for (var usage = 0; usage <= 100; usage += 10)
            {
                window.Update([Segments[0] with { Usage = new BarValue($"{usage}%", Level.High) }, .. Segments[1..]]);
                FinishPendingWork(window);
            }

            return count;
        });

        Assert.Equal(0, resizes);
    }

    [Fact]
    public void TheWholeBarStaysInsideTheScreenWhenItsComponentsChange()
    {
        var primary = MonitorList.GetConnected().Single(monitor => monitor.IsPrimary);
        Assert.True(BarPosition.TryCreate(BarPosition.Maximum, 0, out var rightEdge));
        var settings = BarSettings.Default.WithPlacement(BarPlacement.Initial.With(primary.Id, rightEdge));

        var edges = MeasureWithEachComponentCount(window => window.Left + window.ActualWidth, settings);

        Assert.All(edges, edge => Assert.Equal(SystemParameters.PrimaryScreenWidth, edge, tolerance: 1.5));
    }

    [Fact]
    public void WithoutASavedPlaceTheBarStaysCenteredWhenItsComponentsChange()
    {
        var centers = MeasureWithEachComponentCount(window => window.Left + (window.ActualWidth / 2));

        Assert.All(centers, center => Assert.Equal(centers[0], center, tolerance: 1.5));
    }

    [Fact]
    public void TheBarCanBeMovedOnlyInMoveMode()
    {
        var styles = RunWithWindow(window =>
        {
            var atStart = LetsClicksThrough(window);
            window.StartMoving();
            var moving = LetsClicksThrough(window);
            window.StopMoving();

            return (atStart, moving, LetsClicksThrough(window));
        });

        Assert.Equal((true, false, true), styles);
    }

    [Fact]
    public void AMovedBarKeepsItsPlaceWhileItIsBeingMoved()
    {
        var left = RunWithWindow(window =>
        {
            window.StartMoving();
            window.Left = 40;
            window.Update(Segments);
            FinishPendingWork(window);

            return window.Left;
        });

        Assert.Equal(40, left);
    }

    [Fact]
    public void WindowsCannotMoveTheBarOutOfTheScreen()
    {
        var area = MonitorList.GetConnected().Single(monitor => monitor.IsPrimary).Area;
        var proposed = new Bounds(area.Left + 50, area.Top - 500, area.Left + 350, area.Top - 470);

        var moved = RunWithWindow(window => ProposeMove(new WindowInteropHelper(window).Handle, proposed));

        Assert.InRange(moved.Top, area.Top, area.Bottom - proposed.Height);
        Assert.Equal((proposed.Width, proposed.Height), (moved.Width, moved.Height));
    }

    [Fact]
    public void ABarBeingMovedReturnsToTheScreenWhenItIsOutside()
    {
        var top = RunWithWindow(window =>
        {
            window.StartMoving();
            window.Top = -500;
            window.Update(Segments);
            FinishPendingWork(window);

            return window.Top;
        });

        Assert.InRange(top, SystemParameters.VirtualScreenTop, double.MaxValue);
    }

    [Fact]
    public void AClickThatWasAlreadyReleasedDoesNotFail()
    {
        var (before, after) = RunWithWindow(window =>
        {
            window.StartMoving();
            var left = window.Left;
            window.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
            {
                RoutedEvent = UIElement.MouseLeftButtonDownEvent,
            });
            window.StopMoving();
            window.Update(Segments[..1]);
            window.Update(Segments);
            FinishPendingWork(window);

            return (left, window.Left);
        });

        Assert.Equal(before, after, tolerance: 1.5);
    }

    [Fact]
    public void WithoutASavedPlaceTheBarOpensAtTheTopCenter()
    {
        var primary = MonitorList.GetConnected().Single(monitor => monitor.IsPrimary);

        var bounds = RunWithWindow(window =>
        {
            FinishPendingWork(window);

            return GetBounds(window);
        });

        Assert.Equal(BarLocator.Locate(BarPlacement.Initial, [primary], bounds), (bounds.Left, bounds.Top));
        Assert.InRange(bounds.Top, primary.FreeArea.Top, primary.FreeArea.Top + bounds.Height);
    }

    [Theory]
    [InlineData(100, 60, 100, 60)]
    [InlineData(BarPosition.Maximum, 0, null, 0)]
    public void TheBarOpensAtItsSavedPlaceWithoutLeavingTheScreen(int left, int top, int? expectedLeft, int expectedTop)
    {
        var primary = MonitorList.GetConnected().Single(monitor => monitor.IsPrimary);
        Assert.True(BarPosition.TryCreate(left, top, out var position));
        var settings = BarSettings.Default.WithPlacement(BarPlacement.Initial.With(primary.Id, position));

        var (actualLeft, actualTop, width) = RunWithWindow(
            window =>
            {
                FinishPendingWork(window);

                return (window.Left, window.Top, window.ActualWidth);
            },
            settings);

        Assert.Equal(expectedLeft ?? SystemParameters.PrimaryScreenWidth - width, actualLeft, tolerance: 1.5);
        Assert.Equal(expectedTop, actualTop, tolerance: 1.5);
    }

    [Fact]
    public void TheWholeBarIsDimmedOnlyWhileThePointerIsOverIt()
    {
        ScreenPoint? pointer = null;

        var opacities = RunWithWindow(
            window =>
            {
                var bounds = GetBounds(window);
                var away = CheckPointer(window);
                pointer = new ScreenPoint(bounds.Left, bounds.Top);
                var over = CheckPointer(window);
                var isVisible = window.IsVisible;
                var letsClicksThrough = LetsClicksThrough(window);
                pointer = new ScreenPoint(bounds.Right, bounds.Top);

                return (away, over, isVisible, letsClicksThrough, CheckPointer(window));
            },
            findPointer: () => pointer);

        Assert.Equal((1, 0.15, true, true, 1), opacities);
    }

    [Fact]
    public void ABarBeingMovedIsNeverDimmed()
    {
        ScreenPoint? pointer = null;

        var opacities = RunWithWindow(
            window =>
            {
                var bounds = GetBounds(window);
                pointer = new ScreenPoint(bounds.Left, bounds.Top);
                var beforeMoving = CheckPointer(window);
                window.StartMoving();
                var atOnce = window.Opacity;
                var moving = CheckPointer(window);
                window.StopMoving();

                return (beforeMoving, atOnce, moving, CheckPointer(window));
            },
            findPointer: () => pointer);

        Assert.Equal((0.15, 1, 1, 0.15), opacities);
    }

    [Fact]
    public void AHiddenBarDoesNotAskForThePointer()
    {
        var count = 0;

        var (visible, hidden) = RunWithWindow(
            window =>
            {
                CheckPointer(window);
                var whileVisible = count;
                window.Hide();
                count = 0;
                CheckPointer(window);

                return (whileVisible, count);
            },
            findPointer: () =>
            {
                count++;

                return null;
            });

        Assert.NotEqual(0, visible);
        Assert.Equal(0, hidden);
    }

    [Theory]
    [InlineData(10, 20, true)]
    [InlineData(29, 39, true)]
    [InlineData(9, 20, false)]
    [InlineData(10, 19, false)]
    [InlineData(30, 39, false)]
    [InlineData(29, 40, false)]
    public void ThePointerIsOverTheBarOnlyInsideItsBounds(int x, int y, bool isInside)
    {
        Assert.Equal(isInside, new Bounds(10, 20, 30, 40).Contains(new ScreenPoint(x, y)));
    }

    private static Bounds GetBounds(BarWindow window)
    {
        FinishPendingWork(window);

        return OverlayWindow.GetBounds(new WindowInteropHelper(window).Handle)!.Value;
    }

    private static double CheckPointer(BarWindow window)
    {
        var frame = new DispatcherFrame();
        var wait = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
        wait.Tick += (_, _) => frame.Continue = false;
        wait.Start();
        Dispatcher.PushFrame(frame);
        wait.Stop();

        return window.Opacity;
    }

    private static Bounds ProposeMove(nint window, Bounds proposed)
    {
        const int MovingMessage = 0x216;
        var pointer = Marshal.AllocHGlobal(Marshal.SizeOf<Bounds>());

        try
        {
            Marshal.StructureToPtr(proposed, pointer, fDeleteOld: false);
            _ = SendMessageW(window, MovingMessage, 0, pointer);

            return Marshal.PtrToStructure<Bounds>(pointer);
        }
        finally
        {
            Marshal.FreeHGlobal(pointer);
        }
    }

    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial nint SendMessageW(nint window, int message, nint wParam, nint lParam);

    private static bool LetsClicksThrough(BarWindow window)
    {
        return OverlayWindow.HasClicksThrough(new WindowInteropHelper(window).Handle);
    }

    private static void FinishPendingWork(BarWindow window)
    {
        window.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
    }

    private static double Measure(BarWindow window, BarValue usage, BarValue temperature)
    {
        window.Update([new BarSegment("CPU", usage, temperature, false)]);
        window.UpdateLayout();

        return window.ActualWidth;
    }

    private static List<double> MeasureWithEachComponentCount(
        Func<BarWindow, double> measure,
        BarSettings? settings = null)
    {
        return RunWithWindow(
            window =>
            {
                var measured = new List<double>();

                foreach (var count in ComponentCounts)
                {
                    window.Update(Segments[..count]);
                    FinishPendingWork(window);
                    measured.Add(measure(window));
                }

                return measured;
            },
            settings);
    }

    private static T RunWithWindow<T>(
        Func<BarWindow, T> action,
        BarSettings? settings = null,
        Func<ScreenPoint?>? findPointer = null)
    {
        return StaThread.Run(() =>
        {
            var window = new BarWindow(settings ?? BarSettings.Default, findPointer ?? (() => null));
            window.Update(Segments);
            window.UpdateLayout();
            var result = action(window);
            window.Close();

            return result;
        });
    }

    private static IEnumerable<TextBlock> FindVisibleTexts(DependencyObject parent)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);

            if (child is TextBlock { IsVisible: true } text)
            {
                yield return text;
            }

            foreach (var nested in FindVisibleTexts(child))
            {
                yield return nested;
            }
        }
    }
}
