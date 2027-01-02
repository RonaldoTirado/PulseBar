using System.IO;
using Pulsebar.Core.Measurements;
using Pulsebar.Core.Network;
using Pulsebar.Core.Settings;
using Pulsebar.Events;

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

    private static readonly Snapshot Latest = new(Measurements, NetworkStatus.Wired(hasInternet: true));

    private readonly FakeBar _bar = new();
    private string _now = "now";
    private readonly FakeSettingsStore _store = new();
    private readonly FakeEventWriter _writer = new();
    private readonly BarController _controller;

    public BarControllerTests()
    {
        _controller = CreateController(_store.Current);
    }

    [Fact]
    public void TheMenuDependsOnTheMode()
    {
        Assert.Equal(["Mover", "Barra completa", "Ocultar", "Fondo", "Barra de tareas", "Configuración", "Acerca de", "Salir"], GetMenu());

        _controller.Execute(BarCommand.Move);
        Assert.Equal(["Fijar", "Salir"], GetMenu());

        _controller.Execute(BarCommand.Fix);
        _controller.Execute(BarCommand.Hide);
        Assert.Equal(["Mostrar", "Barra de tareas", "Configuración", "Acerca de", "Salir"], GetMenu());
    }

    [Fact]
    public void TheInformationOpensUnlessTheBarIsBeingMoved()
    {
        _controller.Execute(BarCommand.Move);
        _controller.Execute(BarCommand.About);
        Assert.False(_bar.HasOpenAbout);

        _controller.Execute(BarCommand.Fix);
        _controller.Execute(BarCommand.About);
        Assert.True(_bar.HasOpenAbout);
        Assert.Equal(BarMode.Fixed, _controller.Mode);
    }

    [Fact]
    public void ReservingSpaceIsSavedCheckedAndPreventsMoving()
    {
        _controller.Execute(BarCommand.ReserveSpace);

        Assert.True(_bar.ReservesSpace);
        Assert.True(Assert.Single(_store.Saved).ReservesSpace);
        Assert.True(_controller.IsChecked(BarCommand.ReserveSpace));
        Assert.Equal(["Barra completa", "Ocultar", "Fondo", "Barra de tareas", "Configuración", "Acerca de", "Salir"], GetMenu());

        _controller.Execute(BarCommand.Move);
        Assert.Equal(BarMode.Fixed, _controller.Mode);
        Assert.False(_bar.IsMovable);
    }

    [Fact]
    public void TheFloatingBarReturnsToItsPlace()
    {
        _bar.Dropped = CreatePlace("monitor-2", 10, 20);
        _controller.Execute(BarCommand.Move);
        _controller.Execute(BarCommand.Fix);
        var placement = _bar.Placement;

        _controller.Execute(BarCommand.ReserveSpace);
        _controller.Execute(BarCommand.ReserveSpace);

        Assert.False(_bar.ReservesSpace);
        Assert.False(_store.Saved[^1].ReservesSpace);
        Assert.Same(placement, _bar.Placement);
        Assert.False(_controller.IsChecked(BarCommand.ReserveSpace));
    }

    [Theory]
    [InlineData(BarCommand.Move)]
    [InlineData(BarCommand.Hide)]
    public void SpaceCannotBeReservedWhileMovingOrHidden(object previous)
    {
        _controller.Execute((BarCommand)previous);

        _controller.Execute(BarCommand.ReserveSpace);

        Assert.False(_bar.ReservesSpace);
        Assert.Empty(_store.Saved);
    }

    [Fact]
    public void HidingAndShowingKeepsTheReservedSpaceChosen()
    {
        _controller.Execute(BarCommand.ReserveSpace);
        _controller.Execute(BarCommand.Hide);
        _controller.Execute(BarCommand.Show);

        Assert.True(_controller.Settings.ReservesSpace);
        Assert.True(_controller.IsChecked(BarCommand.ReserveSpace));
    }

    [Fact]
    public void ReservingSpaceWithUnreadSettingsKeepsWhatTheUserAskedFor()
    {
        var controller = CreateController(new LoadedSettings(BarSettings.Default, SettingsLoadStatus.Unreadable));
        _store.Current = new LoadedSettings(BarSettings.Default.WithReservedSpace(true), SettingsLoadStatus.Loaded);

        controller.Execute(BarCommand.ReserveSpace);

        Assert.True(controller.Settings.ReservesSpace);
    }

    [Fact]
    public void MovingEndsOnlyWhenTheUserFixesTheBar()
    {
        _controller.Execute(BarCommand.Move);
        _controller.Publish(Latest);
        Assert.True(_bar.IsMovable);

        _controller.Execute(BarCommand.Fix);
        Assert.False(_bar.IsMovable);
    }

    [Theory]
    [InlineData(BarCommand.Fix)]
    [InlineData(BarCommand.Exit)]
    public void TheChosenPlaceIsSavedWhenMovingEnds(object command)
    {
        _bar.Dropped = CreatePlace("monitor-2", 10, 20);
        _controller.Execute(BarCommand.Move);
        Assert.Empty(_store.Saved);

        _controller.Execute((BarCommand)command);

        var placement = Assert.Single(_store.Saved).Placement;
        Assert.Equal("monitor-2", placement.MonitorId);
        Assert.Equal(_bar.Dropped.Position, placement.Positions["monitor-2"]);
        Assert.Same(placement, _bar.Placement);
    }

    [Fact]
    public void NothingIsSavedWhenTheBarWasNotDragged()
    {
        _controller.Execute(BarCommand.Move);
        _controller.Execute(BarCommand.Fix);

        Assert.Empty(_store.Saved);
        Assert.Null(_bar.Placement);
    }

    [Fact]
    public void AnchoringWhileMovingFixesTheBarAndIgnoresTheDrag()
    {
        _bar.Dropped = CreatePlace("monitor-1", 1, 2);
        _controller.Execute(BarCommand.Move);

        _controller.CancelMove();
        _controller.TryChange(settings => settings.WithPlacement(settings.Placement.AnchoredAt(BarAnchor.TopLeft)));

        Assert.False(_bar.IsMovable);
        Assert.Equal(BarMode.Fixed, _controller.Mode);
        Assert.Equal(BarAnchor.TopLeft, Assert.Single(_store.Saved).Placement.ChosenAnchor);
        Assert.Same(_store.Saved[0].Placement, _bar.Placement);
    }

    [Fact]
    public void AFailedSaveIsReportedAndTheBarKeepsItsPlace()
    {
        _store.Failure = new IOException();
        _bar.Dropped = CreatePlace("monitor-1", 1, 2);

        _controller.Execute(BarCommand.Move);
        _controller.Execute(BarCommand.Fix);

        Assert.Equal(403, Assert.Single(_writer.Ids));
        Assert.Equal("monitor-1", _bar.Placement!.MonitorId);
        Assert.Equal(BarMode.Fixed, _controller.Mode);
    }

    [Fact]
    public void SettingsThatCouldNotBeReadAtStartAreNotLostWhenSaving()
    {
        var controller = CreateController(new LoadedSettings(BarSettings.Default, SettingsLoadStatus.Unreadable));
        var stored = BarSettings.Default.WithBackground(BarBackground.Transparent);
        _store.Current = new LoadedSettings(stored, SettingsLoadStatus.Loaded);
        _bar.Dropped = CreatePlace("monitor-1", 1, 2);

        controller.Execute(BarCommand.Move);
        controller.Execute(BarCommand.Fix);

        var saved = Assert.Single(_store.Saved);
        Assert.Equal(BarBackground.Transparent, saved.Background);
        Assert.Equal("monitor-1", saved.Placement.MonitorId);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void CenteringWaitsUntilTheSettingsCanBeRead(bool isEnabled)
    {
        var unread = new LoadedSettings(BarSettings.Default, SettingsLoadStatus.Unreadable);
        var controller = CreateController(unread);
        _store.Current = unread;

        controller.Execute(BarCommand.BlackTaskbar);
        Assert.False(_bar.CentersWindow);

        _store.Current = new LoadedSettings(BarSettings.Default.WithWindowCentering(isEnabled), SettingsLoadStatus.Loaded);
        controller.Execute(BarCommand.Configure);
        Assert.Equal(isEnabled, _bar.CentersWindow);
    }

    [Fact]
    public void HidingStopsMeasuringAndLateMeasurementsDoNotShowTheBar()
    {
        _controller.Publish(Latest);

        _controller.Execute(BarCommand.Hide);
        _controller.Publish(Latest);

        Assert.True(_bar.IsPaused);
        Assert.Null(_bar.Shown);
    }

    [Fact]
    public void ShowingStartsWithDashesAndMeasuresAgain()
    {
        _controller.Publish(Latest);
        _controller.Execute(BarCommand.Hide);

        _controller.Execute(BarCommand.Show);

        Assert.False(_bar.IsPaused);
        Assert.Equal(["–", "–"], _bar.Shown!.Select(segment => segment.Usage!.Text));
        Assert.Equal(["–", null], _bar.Shown!.Select(segment => segment.Temperature?.Text));

        _controller.Publish(Latest);
        Assert.Equal("10%", _bar.Shown![0].Usage!.Text);
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData(BarCommand.Hide, true)]
    [InlineData(BarCommand.Move, false)]
    public void TheSettingsOpenUnlessTheBarIsMoving(object? previous, bool opens)
    {
        if (previous is BarCommand command)
        {
            _controller.Execute(command);
        }

        _controller.Execute(BarCommand.Configure);

        Assert.Equal(opens, _bar.HasOpenSettings);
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

        Assert.True(_bar.HasExited);
    }

    [Fact]
    public void InternetAndDateTimeAreShownUntilTheyAreHidden()
    {
        _controller.Publish(Latest);
        Assert.Equal(new BarStatus(NetworkSymbol.For(Latest.Network), "now"), _bar.Status);

        _controller.TryChange(settings => settings.WithInternet(false));
        Assert.Equal(new BarStatus(null, "now"), _bar.Status);
        Assert.False(_bar.ReadsInternet);

        _controller.TryChange(settings => settings.WithInternet(true).WithDateTime(false));
        Assert.Equal(new BarStatus(NetworkSymbol.For(Latest.Network), null), _bar.Status);
        Assert.True(_bar.ReadsInternet);
    }

    [Fact]
    public void TheTimeAdvancesWithoutNewMeasurementsUnlessTheBarIsHidden()
    {
        _controller.RefreshDateTime();
        Assert.Null(_bar.Shown);

        _controller.Publish(Latest);
        _now = "later";
        _controller.RefreshDateTime();
        Assert.Equal("later", _bar.Status!.DateTime);

        _controller.Execute(BarCommand.Hide);
        _now = "much later";
        _controller.RefreshDateTime();
        Assert.Null(_bar.Shown);
    }

    [Fact]
    public void ShowingTheBarAgainDoesNotShowAnOldInternetStatus()
    {
        _controller.Publish(Latest);
        _controller.Execute(BarCommand.Hide);
        _controller.Execute(BarCommand.Show);

        Assert.Equal(new BarStatus(NetworkSymbol.For(NetworkStatus.Unavailable), "now"), _bar.Status);
    }

    [Fact]
    public void EachSubmenuOffersThreeBackgrounds()
    {
        Assert.Equal(
            ["Igual que la barra de tareas", "Transparente", "Negro"],
            BarMenu.GetSubmenu(BarCommand.Background).Select(BarMenu.GetText));
        Assert.Equal(["Normal", "Transparente", "Negra"], BarMenu.GetSubmenu(BarCommand.Taskbar).Select(BarMenu.GetText));
        Assert.All(
            Enum.GetValues<BarCommand>().Where(command => command is not (BarCommand.Background or BarCommand.Taskbar)),
            command => Assert.Empty(BarMenu.GetSubmenu(command)));
    }

    [Theory]
    [InlineData(BarCommand.TransparentTaskbar, TaskbarBackground.Transparent)]
    [InlineData(BarCommand.BlackTaskbar, TaskbarBackground.Black)]
    public void TheTaskbarBackgroundIsAppliedSavedAndChecked(object chosen, TaskbarBackground background)
    {
        var command = (BarCommand)chosen;
        Assert.Equal([BarCommand.SameBackgroundAsTaskbar, BarCommand.NormalTaskbar], GetChecked());

        _controller.Execute(command);
        Assert.Equal(background, _bar.TaskbarBackground);
        Assert.Equal(background, Assert.Single(_store.Saved).TaskbarBackground);
        Assert.Equal([BarCommand.SameBackgroundAsTaskbar, command], GetChecked());

        _controller.Execute(BarCommand.NormalTaskbar);
        Assert.Equal(TaskbarBackground.Normal, _bar.TaskbarBackground);
        Assert.Equal([BarCommand.SameBackgroundAsTaskbar, BarCommand.NormalTaskbar], GetChecked());
    }

    [Theory]
    [InlineData(BarCommand.BlackBackground, BarBackground.Black)]
    [InlineData(BarCommand.TransparentBackground, BarBackground.Transparent)]
    public void TheBarBackgroundIsAppliedSavedAndChecked(object chosen, BarBackground background)
    {
        var command = (BarCommand)chosen;

        _controller.Execute(command);
        Assert.Equal(background, _bar.Background);
        Assert.Equal(background, Assert.Single(_store.Saved).Background);
        Assert.Equal([command, BarCommand.NormalTaskbar], GetChecked());

        _controller.Execute(BarCommand.SameBackgroundAsTaskbar);
        Assert.Equal(BarBackground.SameAsTaskbar, _bar.Background);
        Assert.Equal([BarCommand.SameBackgroundAsTaskbar, BarCommand.NormalTaskbar], GetChecked());
    }

    [Fact]
    public void ACopyUsesTheBackgroundTheTaskbarReallyShows()
    {
        _controller.Execute(BarCommand.SameBackgroundAsTaskbar);
        _controller.Execute(BarCommand.BlackTaskbar);
        Assert.Equal(TaskbarBackground.Normal, _bar.CopiedTaskbar);

        _controller.ShowTaskbar(TaskbarBackground.Black);
        Assert.Equal((BarBackground.SameAsTaskbar, TaskbarBackground.Black), (_bar.Background, _bar.CopiedTaskbar));

        _controller.Execute(BarCommand.ReserveSpace);
        Assert.Equal(TaskbarBackground.Black, _bar.CopiedTaskbar);
    }

    [Theory]
    [InlineData(BarCommand.Hide)]
    [InlineData(BarCommand.Move)]
    public void TheBarBackgroundCannotChangeWhileHiddenOrMoving(object previous)
    {
        _controller.Execute((BarCommand)previous);

        _controller.Execute(BarCommand.TransparentBackground);

        Assert.DoesNotContain(BarCommand.Background, _controller.Commands);
        Assert.Equal(BarBackground.SameAsTaskbar, _controller.Settings.Background);
        Assert.Empty(_store.Saved);
    }

    [Fact]
    public void HidingTheBarDoesNotStopCentering()
    {
        _controller.TryChange(settings => settings.WithWindowCentering(true));

        _controller.Execute(BarCommand.Hide);

        Assert.True(_bar.CentersWindow);
    }

    [Fact]
    public void HidingAndShowingTheBarKeepsTheTaskbarBackground()
    {
        _controller.Execute(BarCommand.BlackTaskbar);

        _controller.Execute(BarCommand.Hide);
        Assert.Equal(TaskbarBackground.Black, _bar.TaskbarBackground);

        _controller.Execute(BarCommand.Show);
        Assert.Equal(TaskbarBackground.Black, _bar.TaskbarBackground);
        Assert.Equal(TaskbarBackground.Black, Assert.Single(_store.Saved).TaskbarBackground);
    }

    [Theory]
    [InlineData(BarCommand.Hide, TaskbarBackground.Black)]
    [InlineData(BarCommand.Move, TaskbarBackground.Normal)]
    public void TheTaskbarCanChangeUnlessTheBarIsMoving(object previous, TaskbarBackground expected)
    {
        _controller.Execute((BarCommand)previous);

        _controller.Execute(BarCommand.BlackTaskbar);

        Assert.Equal(expected, _bar.TaskbarBackground);
    }

    [Fact]
    public void AnOfferedUpdateIsShownAndCanBeInstalled()
    {
        _controller.Publish(Latest);
        Assert.False(_bar.Status!.HasUpdate);
        _controller.Execute(BarCommand.Update);
        Assert.Equal(0, _bar.UpdateCount);

        _controller.OfferUpdate(new Version(1, 14, 0));
        Assert.True(_bar.Status.HasUpdate);
        Assert.Equal("Actualizar a la 1.14.0", GetMenu().First());
        _controller.Execute(BarCommand.Update);
        Assert.Equal(1, _bar.UpdateCount);

        _controller.OfferUpdate(null);
        Assert.False(_bar.Status.HasUpdate);
        Assert.DoesNotContain(BarCommand.Update, _controller.Commands);
    }

    [Fact]
    public void AnUpdateIsOfferedInTheMenuWithoutShowingAHiddenBar()
    {
        _controller.Publish(Latest);
        _controller.Execute(BarCommand.Hide);

        _controller.OfferUpdate(new Version(1, 14, 0));

        Assert.Null(_bar.Shown);
        Assert.Contains(BarCommand.Update, _controller.Commands);
    }

    [Fact]
    public void AnUpdateIsNotOfferedInTheMenuWhileMoving()
    {
        _controller.OfferUpdate(new Version(1, 14, 0));

        _controller.Execute(BarCommand.Move);

        Assert.Equal(["Fijar", "Salir"], GetMenu());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheUpdateSearchWaitsUntilTheSettingsCanBeRead(bool isEnabled)
    {
        var unread = new LoadedSettings(BarSettings.Default, SettingsLoadStatus.Unreadable);
        var controller = CreateController(unread);
        _store.Current = unread;

        controller.Execute(BarCommand.BlackTaskbar);
        Assert.Null(_bar.SearchesUpdates);

        _store.Current = new LoadedSettings(BarSettings.Default.WithUpdateSearch(isEnabled), SettingsLoadStatus.Loaded);
        controller.Execute(BarCommand.Configure);
        Assert.Equal(isEnabled, _bar.SearchesUpdates);
    }

    private IEnumerable<BarCommand> GetChecked()
    {
        return Enum.GetValues<BarCommand>().Where(_controller.IsChecked);
    }

    private BarController CreateController(LoadedSettings loaded)
    {
        return new BarController(
            _bar,
            _bar,
            _store,
            loaded,
            new EventReporter(_writer, TimeProvider.System),
            _bar,
            _bar,
            _bar,
            _bar,
            () => _now);
    }

    private static ChosenPlace CreatePlace(string monitorId, int left, int top)
    {
        Assert.True(BarPosition.TryCreate(left, top, out var position));

        return new ChosenPlace(monitorId, position);
    }

    private IEnumerable<string> GetMenu()
    {
        return _controller.Commands.Select(_controller.GetText);
    }
}
