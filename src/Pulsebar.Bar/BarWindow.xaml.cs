using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;

namespace Pulsebar.Bar;

internal sealed partial class BarWindow : Window, IBarView
{
    private const double FullPercent = 100;

    private readonly ObservableCollection<SegmentSlot> _slots = [];
    private nint _handle;
    private bool _isMovable;
    private bool _wasMoved;

    public BarWindow(int opacityPercent)
    {
        InitializeComponent();
        BackgroundBrush.Opacity = opacityPercent / FullPercent;
        Segments.ItemsSource = _slots;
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

    public void SetMovable(bool isMovable)
    {
        _isMovable = isMovable;
        Cursor = isMovable ? Cursors.SizeAll : null;
        MoveOutline.Visibility = isMovable ? Visibility.Visible : Visibility.Collapsed;

        if (_handle != 0)
        {
            OverlayWindow.SetClicksThrough(_handle, isEnabled: !isMovable);
        }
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

    private void Place()
    {
        if (_isMovable || _wasMoved)
        {
            OverlayWindow.KeepOnTop(_handle);
        }
        else
        {
            OverlayWindow.KeepOnTopInCorner(_handle);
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
