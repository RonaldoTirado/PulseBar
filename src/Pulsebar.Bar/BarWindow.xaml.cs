using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;

namespace Pulsebar.Bar;

internal sealed partial class BarWindow : Window
{
    private const double FullPercent = 100;

    private readonly ObservableCollection<SegmentSlot> _slots = [];
    private nint _handle;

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
        OverlayWindow.KeepOnTopInCorner(_handle);
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        _handle = new WindowInteropHelper(this).Handle;
        OverlayWindow.LetClicksThrough(_handle);
    }

    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
        base.OnDpiChanged(oldDpi, newDpi);
        Dispatcher.BeginInvoke(() => OverlayWindow.KeepOnTopInCorner(_handle), DispatcherPriority.Loaded);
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
