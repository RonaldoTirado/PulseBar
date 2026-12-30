using System.Windows;

namespace Pulsebar.Bar;

internal sealed partial class AboutWindow : Window
{
    public AboutWindow(AppVersion version)
    {
        InitializeComponent();
        VersionText.Text = version.Commit is null
            ? $"Versión {version.Number}"
            : $"Versión {version.Number} (compilación {version.Commit})";
    }

    private void OnCloseClick(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
