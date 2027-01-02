using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Pulsebar.Core.Settings;

namespace Pulsebar.Bar;

internal sealed partial class BarWindow : Window, IBarView
{
    private const double MinimumMovingOpacity = 0.3;
    private const double DimmedOpacity = 0.15;
    private const double FloatingCornerRadius = 6;
    private const int MovingMessage = 0x216;
    private const int SettingChangeMessage = 0x1A;
    private const int ColorChangeMessage = 0x320;

    private static readonly Uri IconAddress = new("/Pulsebar.Bar;component/pulsebar.ico", UriKind.Relative);
    private static readonly Uri LightTextAddress = new("/Pulsebar.Bar;component/lighttext.xaml", UriKind.Relative);
    private static readonly Uri DarkTextAddress = new("/Pulsebar.Bar;component/darktext.xaml", UriKind.Relative);
    private static readonly TimeSpan PointerInterval = TimeSpan.FromMilliseconds(100);

    private readonly ObservableCollection<SegmentSlot> _slots = [];
    private readonly BitmapDecoder _icon = BitmapDecoder.Create(
        Application.GetResourceStream(IconAddress).Stream,
        BitmapCreateOptions.None,
        BitmapCacheOption.OnLoad);
    private readonly Func<ScreenPoint?> _findPointer;
    private readonly DispatcherTimer _pointerCheck;
    private readonly ISpaceReservation _reservation;
    private readonly Func<WindowsTheme> _readTheme;
    private readonly IBackdrop _backdrop;
    private BarPlacement _placement;
    private nint _handle;
    private BarBackground _background;
    private TaskbarBackground _taskbar;
    private BarLook? _look;
    private (BarLook Look, bool IsRounded)? _blur;
    private bool _isBlurred;
    private bool _isDimmed;
    private bool _reservesSpace;
    private bool _isMovable;
    private bool _wasMoved;

    public BarWindow(
        BarSettings settings,
        Func<ScreenPoint?> findPointer,
        ISpaceReservation reservation,
        Func<WindowsTheme> readTheme,
        IBackdrop backdrop)
    {
        _readTheme = readTheme;
        _backdrop = backdrop;
        _reservation = reservation;
        _findPointer = findPointer;
        _pointerCheck = new DispatcherTimer { Interval = PointerInterval };
        _pointerCheck.Tick += (_, _) => DimUnderPointer();
        IsVisibleChanged += (_, _) => OnVisibilityChanged();
        InitializeComponent();
        Segments.ItemsSource = _slots;
        _placement = settings.Placement;
        _background = settings.Background;
        RefreshColors();
        _reservesSpace = settings.ReservesSpace;
        ApplyShape();
    }

    private bool IsStrip => _reservesSpace && !_isMovable;

    public void Update(IReadOnlyList<BarSegment> segments, BarStatus status)
    {
        Status.Content = status;
        Brand.DataContext = status;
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
        var chosen = _wasMoved && OverlayWindow.GetBounds(_handle) is { } bounds
            ? BarLocator.Describe(MonitorList.GetConnected(), bounds)
            : null;
        SetMovable(false);

        return chosen;
    }

    public void SetBackground(BarBackground background, TaskbarBackground taskbar)
    {
        _background = background;
        _taskbar = taskbar;
        RefreshColors();
        ApplyLook();
    }

    public void SetReservedSpace(bool reservesSpace)
    {
        if (_reservesSpace != reservesSpace)
        {
            _reservesSpace = reservesSpace;
            ApplyShape();
        }
    }

    public void PlaceAt(BarPlacement placement)
    {
        _placement = placement;
        ApplyLook();
        Place();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        _handle = new WindowInteropHelper(this).Handle;
        HwndSource.FromHwnd(_handle).AddHook(HandleMessage);
        OverlayWindow.SetClicksThrough(_handle, isEnabled: !_isMovable);
        ShowSharpIcon(VisualTreeHelper.GetDpi(this));
        ApplyBackground();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        _reservation.Release();
    }

    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
        base.OnDpiChanged(oldDpi, newDpi);
        ShowSharpIcon(newDpi);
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

    private void ShowSharpIcon(DpiScale dpi)
    {
        var pixels = AppIcon.Width * dpi.DpiScaleX;
        var frames = _icon.Frames.OrderBy(frame => frame.PixelWidth).ToList();

        AppIcon.Source = frames.Find(frame => frame.PixelWidth >= pixels) ?? frames[^1];
    }

    private void SetMovable(bool isMovable)
    {
        _isMovable = isMovable;
        Cursor = isMovable ? Cursors.SizeAll : null;
        MoveOutline.Visibility = isMovable ? Visibility.Visible : Visibility.Collapsed;
        ApplyLook();
        WatchPointer();

        if (_reservesSpace)
        {
            ApplyShape();
        }

        if (_handle != 0)
        {
            OverlayWindow.SetClicksThrough(_handle, isEnabled: !isMovable);
        }
    }

    private void ApplyShape()
    {
        ApplyLook();
        FitToContent();
        WatchPointer();

        if (!IsStrip)
        {
            _reservation.Release();
        }

        if (IsVisible)
        {
            UpdateLayout();
            Place();
        }
    }

    private void ApplyLook()
    {
        ApplyBackground();
        Panel.CornerRadius = new CornerRadius(IsStrip ? 0 : FloatingCornerRadius);
        SegmentsFit.HorizontalAlignment = IsStrip ? GetStripAlignment() : HorizontalAlignment.Stretch;
    }

    private void RefreshColors()
    {
        var look = BarLook.Create(_background, _taskbar, _readTheme());

        if (look == _look)
        {
            return;
        }

        if (look.HasDarkText != _look?.HasDarkText)
        {
            Resources.MergedDictionaries.Clear();
            Resources.MergedDictionaries.Add(
                new ResourceDictionary { Source = look.HasDarkText ? DarkTextAddress : LightTextAddress });
        }

        _look = look;
    }

    private void ApplyBackground()
    {
        if (_look is not { } look)
        {
            return;
        }

        ApplyBlur(look);
        var opacity = _isBlurred ? 0 : look.Opacity;

        BackgroundBrush.Color = look.Color;
        BackgroundBrush.Opacity = _isMovable ? Math.Max(opacity, MinimumMovingOpacity) : opacity;
    }

    private void ApplyBlur(BarLook look)
    {
        (BarLook, bool)? wanted = look.IsBlurred && !_isDimmed ? (look, !IsStrip) : null;

        if (_handle == 0 || wanted == _blur)
        {
            return;
        }

        _blur = wanted;
        _isBlurred = wanted is not null && _backdrop.TryBlur(_handle, look.Color, isRounded: !IsStrip);

        if (!_isBlurred)
        {
            _backdrop.Remove(_handle);
        }
    }

    private HorizontalAlignment GetStripAlignment()
    {
        return _placement.ChosenAnchor switch
        {
            BarAnchor.TopLeft => HorizontalAlignment.Left,
            BarAnchor.TopRight => HorizontalAlignment.Right,
            _ => HorizontalAlignment.Center,
        };
    }

    private void OnVisibilityChanged()
    {
        WatchPointer();

        if (!IsVisible)
        {
            _reservation.Release();
        }
    }

    private void WatchPointer()
    {
        _pointerCheck.IsEnabled = IsVisible && !_isMovable && !IsStrip;

        if (!_pointerCheck.IsEnabled)
        {
            SetDimmed(false);
        }
    }

    private void DimUnderPointer()
    {
        var isUnderPointer = _findPointer() is { } pointer
            && OverlayWindow.GetBounds(_handle) is { } bounds
            && bounds.Contains(pointer);

        SetDimmed(isUnderPointer);
    }

    private void SetDimmed(bool isDimmed)
    {
        if (_isDimmed != isDimmed)
        {
            _isDimmed = isDimmed;
            Opacity = isDimmed ? DimmedOpacity : 1;
            ApplyBackground();
        }
    }

    private nint HandleMessage(nint window, int message, nint wParam, nint lParam, ref bool isHandled)
    {
        if (message == MovingMessage)
        {
            isHandled = true;
            KeepOnScreen(lParam);

            return 1;
        }

        if (message is SettingChangeMessage or ColorChangeMessage)
        {
            RefreshColors();
            ApplyBackground();
        }
        else if (TopEdgeReservation.IsTaskbarRestart(message))
        {
            _reservation.Release();
            Dispatcher.BeginInvoke(Place);
        }
        else if (TopEdgeReservation.IsEdgeChange(message, wParam))
        {
            _reservation.Recheck();
            Dispatcher.BeginInvoke(Place);
        }

        return 0;
    }

    private static void KeepOnScreen(nint lParam)
    {
        var proposed = Marshal.PtrToStructure<Bounds>(lParam);
        Marshal.StructureToPtr(
            BarLocator.KeepOnScreen(MonitorList.GetConnected(), proposed),
            lParam,
            fDeleteOld: false);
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
        if (IsStrip)
        {
            PlaceStrip();
        }
        else if (FindPlace() is { } point)
        {
            OverlayWindow.KeepOnTopAt(_handle, point.X, point.Y);
        }
        else
        {
            OverlayWindow.KeepOnTop(_handle);
        }
    }

    private void PlaceStrip()
    {
        if (!IsVisible || BarLocator.FindMonitor(_placement, MonitorList.GetConnected()) is not { Area: var area })
        {
            return;
        }

        FillWidth(area);

        if (OverlayWindow.GetBounds(_handle) is not { } bounds)
        {
            return;
        }

        var strip = _reservation.Reserve(_handle, area with { Bottom = area.Top + bounds.Height });

        FillWidth(strip);
        OverlayWindow.KeepOnTopAt(_handle, strip.Left, strip.Top);
    }

    private void FillWidth(Bounds area)
    {
        Width = area.Width / VisualTreeHelper.GetDpi(this).DpiScaleX;
        UpdateLayout();
    }

    private void ShowFittedToContent()
    {
        Show();
        FitToContent();
    }

    private void FitToContent()
    {
        SizeToContent = SizeToContent.Manual;

        if (IsStrip)
        {
            SizeToContent = SizeToContent.Height;
        }
        else
        {
            ClearValue(WidthProperty);
            SizeToContent = SizeToContent.WidthAndHeight;
        }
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
