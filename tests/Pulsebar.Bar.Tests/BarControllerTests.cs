using Pulsebar.Core.Measurements;
using Pulsebar.Core.Settings;

namespace Pulsebar.Bar.Tests;

public class BarControllerTests
{
    private static readonly ComponentMeasurement[] Measurements =
    [
        ComponentMeasurement.Active(
            new Component(ComponentKind.Cpu, "cpu", "CPU"),
            Reading.FromUsagePercent(10),
            Reading.FromTemperatureCelsius(50)),
        ComponentMeasurement.Active(
            new Component(ComponentKind.Gpu, "gpu", "UHD 630"),
            Reading.FromUsagePercent(5),
            Reading.Unsupported),
    ];

    private readonly FakeBar _bar = new();
    private readonly BarController _controller;
    private bool _hasExited;

    public BarControllerTests()
    {
        _controller = new BarController(_bar, _bar, BarSettings.Default, () => _hasExited = true);
    }

    [Fact]
    public void TheMenuDependsOnTheMode()
    {
        Assert.Equal(["Mover", "Ocultar", "Salir"], GetMenu());

        _controller.Execute(BarCommand.Move);
        Assert.Equal(["Fijar", "Salir"], GetMenu());

        _controller.Execute(BarCommand.Fix);
        _controller.Execute(BarCommand.Hide);
        Assert.Equal(["Mostrar", "Salir"], GetMenu());
    }

    [Fact]
    public void MovingEndsOnlyWhenTheUserFixesTheBar()
    {
        _controller.Execute(BarCommand.Move);
        _controller.Publish(Measurements);
        Assert.True(_bar.IsMovable);

        _controller.Execute(BarCommand.Fix);
        Assert.False(_bar.IsMovable);
    }

    [Fact]
    public void HidingStopsMeasuringAndLateMeasurementsDoNotShowTheBar()
    {
        _controller.Publish(Measurements);

        _controller.Execute(BarCommand.Hide);
        _controller.Publish(Measurements);

        Assert.True(_bar.IsPaused);
        Assert.Null(_bar.Shown);
    }

    [Fact]
    public void ShowingStartsWithDashesAndMeasuresAgain()
    {
        _controller.Publish(Measurements);
        _controller.Execute(BarCommand.Hide);

        _controller.Execute(BarCommand.Show);

        Assert.False(_bar.IsPaused);
        Assert.Equal(["–", "–"], _bar.Shown!.Select(segment => segment.Usage!.Text));
        Assert.Equal(["–", null], _bar.Shown!.Select(segment => segment.Temperature?.Text));

        _controller.Publish(Measurements);
        Assert.Equal("10%", _bar.Shown![0].Usage!.Text);
    }

    [Fact]
    public void ACommandOutsideTheMenuIsIgnored()
    {
        _controller.Execute(BarCommand.Hide);

        _controller.Execute(BarCommand.Move);

        Assert.Equal(BarMode.Hidden, _controller.Mode);
        Assert.False(_bar.IsMovable);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(BarCommand.Move)]
    [InlineData(BarCommand.Hide)]
    public void TheUserCanAlwaysExit(object? previous)
    {
        if (previous is BarCommand command)
        {
            _controller.Execute(command);
        }

        _controller.Execute(BarCommand.Exit);

        Assert.True(_hasExited);
    }

    private IEnumerable<string> GetMenu()
    {
        return BarMenu.GetCommands(_controller.Mode).Select(BarMenu.GetText);
    }
}
