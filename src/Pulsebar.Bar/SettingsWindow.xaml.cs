using System.ComponentModel;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using Pulsebar.Core.Settings;

namespace Pulsebar.Bar;

internal sealed partial class SettingsWindow : Window
{
    private readonly BarController _controller;
    private readonly SettingsEditor _editor;

    public SettingsWindow(BarController controller, IStartup startup)
    {
        _controller = controller;
        _editor = new SettingsEditor(controller, startup);
        InitializeComponent();
        OpacitySlider.Maximum = BarSettings.MaximumOpacityPercent;
        OpacitySlider.Minimum = BarSettings.MinimumOpacityPercent;
        MaxHeight = SystemParameters.WorkArea.Height;
        DataContext = _editor;
        controller.Changed += OnChanged;
    }

    protected override void OnActivated(EventArgs e)
    {
        base.OnActivated(e);
        _editor.RefreshStartup();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        OpacitySlider.GetBindingExpression(RangeBase.ValueProperty).UpdateSource();
        _editor.CommitThresholds();
        base.OnClosing(e);
    }

    protected override void OnClosed(EventArgs e)
    {
        _controller.Changed -= OnChanged;
        base.OnClosed(e);
    }

    private void OnChanged(object? sender, EventArgs e)
    {
        _editor.Refresh();
    }

    private void OnThresholdKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            CommitRow(sender);
        }
    }

    private void OnThresholdLostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (e.NewFocus is Visual focused && !((Visual)sender).IsAncestorOf(focused))
        {
            CommitRow(sender);
        }
    }

    private static void CommitRow(object row)
    {
        ((ThresholdRow)((FrameworkElement)row).DataContext).Commit();
    }
}
