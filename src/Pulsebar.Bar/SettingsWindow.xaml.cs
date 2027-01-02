using System.Windows;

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
        MaxHeight = SystemParameters.WorkArea.Height;
        DataContext = _editor;
        controller.Changed += OnChanged;
    }

    protected override void OnActivated(EventArgs e)
    {
        base.OnActivated(e);
        _editor.RefreshStartup();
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

    private void OnApply(object sender, RoutedEventArgs e)
    {
        _editor.Apply();
    }
}
