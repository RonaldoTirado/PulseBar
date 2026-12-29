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
        var edges = RunWithWindow(window =>
        {
            var measured = new List<double>();

            foreach (var count in ComponentCounts)
            {
                window.Update(Segments[..count]);
                FinishPendingWork(window);
                measured.Add(window.Left + window.ActualWidth);
            }

            return measured;
        });

        Assert.All(edges, edge => Assert.Equal(edges[0], edge, tolerance: 1.5));
        Assert.All(edges, edge => Assert.InRange(edge, 0, SystemParameters.WorkArea.Right));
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

    private static T RunWithWindow<T>(Func<BarWindow, T> action, BarSettings? settings = null)
    {
        return StaThread.Run(() =>
        {
            var window = new BarWindow(settings ?? BarSettings.Default);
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
