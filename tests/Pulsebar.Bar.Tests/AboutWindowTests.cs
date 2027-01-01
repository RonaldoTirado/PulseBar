using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace Pulsebar.Bar.Tests;

public class AboutWindowTests
{
    [Theory]
    [InlineData("1.4.2+43b8e09db60fe3efd3a1d05c0fb030af4a115266", "1.4.2", "43b8e09")]
    [InlineData("1.4.2", "1.4.2", null)]
    [InlineData("1.4.2+43b", "1.4.2", null)]
    public void TheVersionIsSeparatedFromItsCommit(string text, string number, string? commit)
    {
        Assert.Equal(new AppVersion(number, commit), AppVersion.Parse(text));
    }

    [Fact]
    public void TheCurrentVersionIsTheOneOfTheProgram()
    {
        var expected = typeof(AppVersion).Assembly.GetName().Version!.ToString(fieldCount: 3);

        Assert.Equal(expected, AppVersion.Current.Number);
    }

    [Theory]
    [InlineData("43b8e09", "Versión 1.4.2 (compilación 43b8e09)")]
    [InlineData(null, "Versión 1.4.2")]
    public void TheWindowShowsTheVersionAndItsButtonClosesIt(string? commit, string expected)
    {
        var (text, isClosed) = StaThread.Run(() =>
        {
            var hasClosed = false;
            var window = new AboutWindow(new AppVersion("1.4.2", commit)) { ShowActivated = false };
            window.Closed += (_, _) => hasClosed = true;
            window.Show();
            var button = ((StackPanel)window.Content).Children.OfType<Button>().Single();
            button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));

            return (window.VersionText.Text, hasClosed);
        });

        Assert.Equal(expected, text);
        Assert.True(isClosed);
    }

    [Fact]
    public void TheWindowShowsTheAuthor()
    {
        var text = StaThread.Run(() => new AboutWindow(new AppVersion("1.4.2", null)).AuthorText.Text);

        Assert.Equal("Autor: J. Ronaldo Tirado B.", text);
    }
}
