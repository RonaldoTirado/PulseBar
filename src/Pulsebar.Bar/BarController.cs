using Pulsebar.Core.Measurements;
using Pulsebar.Core.Settings;

namespace Pulsebar.Bar;

internal sealed class BarController(IBarView view, IMeasuring measuring, BarSettings settings, Action exit)
{
    private IReadOnlyList<ComponentMeasurement> _latest = [];

    public BarMode Mode { get; private set; }

    public void Publish(IReadOnlyList<ComponentMeasurement> measurements)
    {
        if (Mode == BarMode.Hidden)
        {
            return;
        }

        _latest = measurements;
        view.Update(BarContent.Create(measurements, settings));
    }

    public void Execute(BarCommand command)
    {
        if (!BarMenu.GetCommands(Mode).Contains(command))
        {
            return;
        }

        switch (command)
        {
            case BarCommand.Move:
                SetMovable(true);
                break;
            case BarCommand.Fix:
                SetMovable(false);
                break;
            case BarCommand.Hide:
                Hide();
                break;
            case BarCommand.Show:
                Show();
                break;
            case BarCommand.Exit:
                exit();
                break;
        }
    }

    private void SetMovable(bool isMovable)
    {
        Mode = isMovable ? BarMode.Moving : BarMode.Fixed;
        view.SetMovable(isMovable);
    }

    private void Hide()
    {
        Mode = BarMode.Hidden;
        measuring.Pause();
        view.Hide();
    }

    private void Show()
    {
        Mode = BarMode.Fixed;

        if (_latest.Count > 0)
        {
            Publish([.. _latest.Select(measurement => measurement.WithoutValues())]);
        }

        measuring.Resume();
    }
}
