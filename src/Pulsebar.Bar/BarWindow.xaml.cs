using System.Collections.ObjectModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using Pulsebar.Core.Settings;

namespace Pulsebar.Bar;

internal sealed partial class BarWindow : Window, IBarView
{
    private const double FullPercent = 100;
    private const double DimmedOpacity = 0.15;
    private const int MovingMessage = 0x216;

    private static readonly TimeSpan PointerInterval = TimeSpan.FromMilliseconds(100);

    private readonly ObservableCollection<SegmentSlot> _slots = [];
    private readonly Func<ScreenPoint?> _findPointer;
    private readonly DispatcherTimer _pointerCheck;
    private BarPlacement _placement;
    private nint _handle;
    private bool _isMovable;
    private bool _wasMoved;

    public BarWindow(BarSettings settings, Func<ScreenPoint?> findPointer)
    {
        _findPointer = findPointer;
        _pointerCheck = new DispatcherTimer { Interval = PointerInterval };
        _pointerCheck.Tick += (_, _) => DimUnderPointer();
        IsVisibleChanged += (_, _) => WatchPointer();
        InitializeComponent();
        SetOpacity(settings.OpacityPercent);
        Segments.ItemsSource = _slots;
        _placement = settings.Placement;
    }

    public void Update(IReadOnlyList<BarSegment> segments)
    {
        UpdateSlots(segments);

        if (!IsVisible)
        {
            ShowFittedToContent();
        }

        UpdateLayout();
        Place();
    }

    public void StartMoving()
    {
        _wasMoved = false;
        SetMovable(true);
    }

    public ChosenPlace? StopMoving()
    {
        SetMovable(false);

        return _wasMoved && OverlayWindow.GetBounds(_handle) is { } bounds
            ? BarLocator.Describe(MonitorList.GetConnected(), bounds)
            : null;
    }

    public void SetOpacity(int percent)
    {
        BackgroundBrush.Opacity = percent / FullPercent;
    }

    public void PlaceAt(BarPlacement placement)
    {
        _placement = placement;
        Place();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        _handle = new WindowInteropHelper(this).Handle;
        HwndSource.FromHwnd(_handle).AddHook(KeepOnScreenWhileMoving);
        OverlayWindow.SetClicksThrough(_handle, isEnabled: !_isMovable);
    }

    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
        base.OnDpiChanged(oldDpi, newDpi);
        Dispatcher.BeginInvoke(Place, DispatcherPriority.Loaded);
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);

        if (_isMovable && Mouse.LeftButton == MouseButtonState.Pressed)
        {
            var (left, top) = (Left, Top);
            DragMove();
            _wasMoved |= Left != left || Top != top;
        }
    }

    private void SetMovable(bool isMovable)
    {
        _isMovable = isMovable;
        Cursor = isMovable ? Cursors.SizeAll : null;
        MoveOutline.Visibility = isMovable ? Visibility.Visible : Visibility.Collapsed;
        WatchPointer();

        if (_handle != 0)
        {
            OverlayWindow.SetClicksThrough(_handle, isEnabled: !isMovable);
        }
    }

    private void WatchPointer()
    {
        _pointerCheck.IsEnabled = IsVisible && !_isMovable;

        if (!_pointerCheck.IsEnabled)
        {
            Opacity = 1;
        }
    }

    private void DimUnderPointer()
    {
        var isUnderPointer = _findPointer() is { } pointer
            && OverlayWindow.GetBounds(_handle) is { } bounds
            && bounds.Contains(pointer);

        Opacity = isUnderPointer ? DimmedOpacity : 1;
    }

    private static nint KeepOnScreenWhileMoving(nint window, int message, nint wParam, nint lParam, ref bool isHandled)
    {
        if (message != MovingMessage)
        {
            return 0;
        }

        var proposed = Marshal.PtrToStructure<Bounds>(lParam);
        Marshal.StructureToPtr(
            BarLocator.KeepOnScreen(MonitorList.GetConnected(), proposed),
            lParam,
            fDeleteOld: false);
        isHandled = true;

        return 1;
    }

    private (int X, int Y)? FindPlace()
    {
        if (OverlayWindow.GetBounds(_handle) is not { } bounds)
        {
            return null;
        }

        var monitors = MonitorList.GetConnected();

        if (!_isMovable)
        {
            return BarLocator.Locate(_placement, monitors, bounds);
        }

        var visible = BarLocator.KeepOnScreen(monitors, bounds);

        return visible == bounds ? null : (visible.Left, visible.Top);
    }

    private void Place()
    {
        if (FindPlace() is { } point)
        {
            OverlayWindow.KeepOnTopAt(_handle, point.X, point.Y);
        }
        else
        {
            OverlayWindow.KeepOnTop(_handle);
        }
    }

    private void ShowFittedToContent()
    {
        Show();
        SizeToContent = SizeToContent.Manual;
        SizeToContent = SizeToContent.WidthAndHeight;
    }

    private void UpdateSlots(IReadOnlyList<BarSegment> segments)
    {
        while (_slots.Count > segments.Count)
        {
            _slots.RemoveAt(_slots.Count - 1);
        }

        for (var i = 0; i < segments.Count; i++)
        {
            if (i < _slots.Count)
            {
                _slots[i].Update(segments[i]);
            }
            else
            {
                _slots.Add(new SegmentSlot(segments[i]));
            }
        }
    }
}
