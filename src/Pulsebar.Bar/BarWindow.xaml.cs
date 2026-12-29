using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using Pulsebar.Core.Settings;

namespace Pulsebar.Bar;

internal sealed partial class BarWindow : Window, IBarView
{
    private const double FullPercent = 100;

    private readonly ObservableCollection<SegmentSlot> _slots = [];
    private BarPlacement _placement;
    private nint _handle;
    private bool _isMovable;
    private bool _wasMoved;

    public BarWindow(BarSettings settings)
    {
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

        if (_handle != 0)
        {
            OverlayWindow.SetClicksThrough(_handle, isEnabled: !isMovable);
        }
    }

    private void Place()
    {
        var target = _isMovable || OverlayWindow.GetBounds(_handle) is not { } bounds
            ? null
            : BarLocator.Locate(_placement, MonitorList.GetConnected(), bounds);

        if (target is { } point)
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
