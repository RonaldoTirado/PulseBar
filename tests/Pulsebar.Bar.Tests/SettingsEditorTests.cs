using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Pulsebar.Core.Levels;
using Pulsebar.Core.Measurements;
using Pulsebar.Core.Network;
using Pulsebar.Core.Settings;
using Pulsebar.Events;

namespace Pulsebar.Bar.Tests;

public class SettingsEditorTests
{
    private static readonly Component Cpu = new(ComponentKind.Cpu, "cpu", "CPU");
    private static readonly Component Ram = new(ComponentKind.Ram, "ram", "RAM");

    private readonly FakeBar _bar = new();
    private readonly FakeSettingsStore _store = new();
    private readonly FakeStartup _startup = new();
    private readonly BarController _controller;
    private readonly SettingsEditor _editor;

    public SettingsEditorTests()
    {
        _controller = new BarController(
            _bar,
            _bar,
            _store,
            _store.Current,
            new EventReporter(new FakeEventWriter(), TimeProvider.System),
            _bar,
            _bar,
            _bar,
            _bar,
            () => "now");
        Publish(Cpu, Ram);
        _editor = new SettingsEditor(_controller, _startup);
        _controller.Changed += (_, _) => _editor.Refresh();
    }

    [Fact]
    public void NewLimitsAreSavedAndColorTheBarWhenApplied()
    {
        WriteUsage("30", "40");
        Assert.Empty(_store.Saved);
        Assert.Equal(60, _controller.Settings.GetThresholds(Metric.Usage).High);

        _editor.Apply();

        Assert.Equal(new Thresholds(30, 40), Assert.Single(_store.Saved).GetThresholds(Metric.Usage));
        Assert.Equal(Level.Critical, _bar.Shown![0].Usage!.Level);
        Assert.Null(_editor.Thresholds[0].Error);
    }

    [Theory]
    [InlineData("", "95")]
    [InlineData("ochenta", "95")]
    [InlineData("-5", "95")]
    [InlineData("80.5", "95")]
    [InlineData("0", "95")]
    [InlineData("95", "95")]
    [InlineData("96", "95")]
    [InlineData("80", "101")]
    [InlineData("80", "999999999999")]
    public void AnInvalidLimitPreventsApplyingAnythingAndKeepsWhatWasWritten(string high, string critical)
    {
        WriteUsage(high, critical);
        _editor.OpacityPercent = 50;
        _editor.StartsWithWindows = true;

        _editor.Apply();

        var row = _editor.Thresholds[0];
        Assert.Equal((high, critical), (row.HighText, row.CriticalText));
        Assert.Contains("del 1 al 100", row.Error, StringComparison.Ordinal);
        Assert.Empty(_store.Saved);
        Assert.False(_startup.Current);
        Assert.True(_editor.CanApply);
    }

    [Fact]
    public void ARejectionIsExplainedUntilThatRowIsEditedAgain()
    {
        WriteUsage("200", "95");
        _editor.Apply();

        _editor.Components[0].IsVisible = false;
        Assert.NotNull(_editor.Thresholds[0].Error);

        _editor.Thresholds[0].HighText = "7";
        Assert.Null(_editor.Thresholds[0].Error);
    }

    [Fact]
    public void ChangingASettingKeepsTheSameRows()
    {
        var rows = _editor.Components;

        WriteUsage("70", "95");
        rows[0].IsVisible = false;

        Assert.Same(rows, _editor.Components);
        Assert.False(rows[0].IsVisible);
    }

    [Fact]
    public void ChangesMadeWhileTheFileWasLockedAreAppliedOverItsContent()
    {
        var controller = new BarController(
            _bar,
            _bar,
            _store,
            new LoadedSettings(BarSettings.Default, SettingsLoadStatus.Unreadable),
            new EventReporter(new FakeEventWriter(), TimeProvider.System),
            _bar,
            _bar,
            _bar,
            _bar,
            () => "now");
        _store.Current = new LoadedSettings(BarSettings.Default, SettingsLoadStatus.Unreadable);
        _store.Failure = new IOException();
        Assert.True(controller.TryChange(settings => settings.TryWithOpacity(50, out var updated) ? updated : null));

        Assert.True(BarSettings.Default.TryWithThresholds(Metric.Usage, 10, 20, out var stored));
        _store.Current = new LoadedSettings(stored, SettingsLoadStatus.Loaded);
        _store.Failure = null;
        controller.Execute(BarCommand.Configure);

        var saved = Assert.Single(_store.Saved);
        Assert.Equal(50, saved.OpacityPercent);
        Assert.Equal(new Thresholds(10, 20), saved.GetThresholds(Metric.Usage));
        Assert.False(controller.HasUnsavedChanges);
    }

    [Fact]
    public void OpeningTheSettingsAppliesAFileThatWasLockedAtStart()
    {
        var controller = new BarController(
            _bar,
            _bar,
            _store,
            new LoadedSettings(BarSettings.Default, SettingsLoadStatus.Unreadable),
            new EventReporter(new FakeEventWriter(), TimeProvider.System),
            _bar,
            _bar,
            _bar,
            _bar,
            () => "now");
        Assert.True(BarSettings.Default.TryWithOpacity(40, out var stored));
        _store.Current = new LoadedSettings(stored, SettingsLoadStatus.Loaded);

        controller.Execute(BarCommand.Configure);

        Assert.Equal(40, _bar.OpacityPercent);
        Assert.Empty(_store.Saved);
    }

    [Fact]
    public void EverythingPendingIsAppliedAndSavedTogether()
    {
        _editor.Thresholds[0].HighText = "30";
        _editor.OpacityPercent = 50;
        _editor.ShowsInternet = false;
        _editor.Components[0].IsVisible = false;
        _editor.Anchors[0].IsChosen = true;
        _editor.StartsWithWindows = true;
        Assert.Empty(_store.Saved);
        Assert.False(_startup.Current);

        _editor.Apply();

        var saved = Assert.Single(_store.Saved);
        Assert.Equal(new Thresholds(30, 80), saved.GetThresholds(Metric.Usage));
        Assert.Equal((50, false), (saved.OpacityPercent, saved.ShowsInternet));
        Assert.Equal(["cpu"], saved.Visibility.HiddenIds);
        Assert.Equal(BarAnchor.TopLeft, saved.Placement.ChosenAnchor);
        Assert.True(_startup.Current);
        Assert.False(_editor.CanApply);
    }

    [Fact]
    public void ApplyIsAvailableOnlyWhileSomethingIsDifferent()
    {
        Action[] changes =
        [
            () => _editor.Thresholds[0].HighText = "30",
            () => _editor.OpacityPercent = 50,
            () => _editor.ShowsInternet = false,
            () => _editor.ShowsDateTime = false,
            () => _editor.CentersWindow = false,
            () => _editor.SearchesUpdates = false,
            () => _editor.Components[0].IsVisible = false,
            () => _editor.Anchors[0].IsChosen = true,
            () => _editor.StartsWithWindows = true,
        ];
        Action[] returns =
        [
            () => _editor.Thresholds[0].HighText = "60",
            () => _editor.OpacityPercent = 100,
            () => _editor.ShowsInternet = true,
            () => _editor.ShowsDateTime = true,
            () => _editor.CentersWindow = true,
            () => _editor.SearchesUpdates = true,
            () => _editor.Components[0].IsVisible = true,
            () => _editor.Anchors[1].IsChosen = true,
            () => _editor.StartsWithWindows = false,
        ];
        Assert.False(_editor.CanApply);

        foreach (var (change, goBack) in changes.Zip(returns))
        {
            change();
            Assert.True(_editor.CanApply);
            goBack();
            Assert.False(_editor.CanApply);
        }

        _editor.Apply();
        Assert.Empty(_store.Saved);
    }

    [Fact]
    public void AChangeFromTheMenuKeepsWhatIsPending()
    {
        _editor.OpacityPercent = 50;
        _editor.Thresholds[0].HighText = "30";

        _controller.Execute(BarCommand.ReserveSpace);
        Assert.Equal((50, "30"), (_editor.OpacityPercent, _editor.Thresholds[0].HighText));
        Assert.Equal(100, _store.Saved[^1].OpacityPercent);

        _editor.Apply();
        Assert.True(_store.Saved[^1].ReservesSpace);
        Assert.Equal(50, _store.Saved[^1].OpacityPercent);
    }

    [Fact]
    public void AValidChangeClearsTheError()
    {
        WriteUsage("x", "95");
        _editor.Apply();

        WriteUsage(" 70 ", "95");
        _editor.Apply();

        Assert.Null(_editor.Thresholds[0].Error);
        Assert.Equal("70", _editor.Thresholds[0].HighText);
    }

    [Fact]
    public void LeavingTheLimitsAsTheyWereSavesNothing()
    {
        _editor.Apply();

        Assert.Empty(_store.Saved);
    }

    [Fact]
    public void HidingAComponentRemovesItFromTheBarAndTheLastOneCannotBeHidden()
    {
        _editor.Components[0].IsVisible = false;
        Assert.Equal(2, _bar.Shown!.Count);
        _editor.Apply();

        Assert.Equal("RAM", Assert.Single(_bar.Shown!).Name);
        Assert.Equal([(false, true), (true, false)], _editor.Components.Select(row => (row.IsVisible, row.CanChange)));

        _editor.Components[1].IsVisible = false;
        _editor.Apply();

        Assert.Equal("RAM", Assert.Single(_bar.Shown!).Name);
        Assert.Single(_store.Saved);

        _editor.Components[0].IsVisible = true;
        _editor.Apply();

        Assert.Equal(2, _bar.Shown!.Count);
        Assert.All(_editor.Components, row => Assert.True(row.CanChange));
    }

    [Fact]
    public void InternetAndDateTimeAreHiddenAndSavedSeparately()
    {
        Assert.Equal((true, true), (_editor.ShowsInternet, _editor.ShowsDateTime));

        _editor.ShowsInternet = false;
        _editor.Apply();
        Assert.Equal((false, true), (_editor.ShowsInternet, _editor.ShowsDateTime));
        Assert.Null(_bar.Status!.Internet);

        _editor.ShowsDateTime = false;
        _editor.Apply();
        Assert.Equal(new BarStatus(null, null), _bar.Status);
        Assert.Equal((false, false), (_store.Saved[^1].ShowsInternet, _store.Saved[^1].ShowsDateTime));
        Assert.Equal(2, _bar.Shown!.Count);
    }

    [Fact]
    public void CenteringIsOnUntilItIsTurnedOffAndApplied()
    {
        Assert.True(_editor.CentersWindow);

        _editor.CentersWindow = false;
        Assert.Null(_bar.CentersWindow);

        _editor.Apply();
        Assert.False(_bar.CentersWindow);
        Assert.False(Assert.Single(_store.Saved).CentersWindow);
    }

    [Fact]
    public void TheUpdateSearchIsOnUntilItIsTurnedOffAndApplied()
    {
        Assert.True(_editor.SearchesUpdates);

        _editor.SearchesUpdates = false;
        Assert.Empty(_store.Saved);

        _editor.Apply();
        Assert.False(Assert.Single(_store.Saved).SearchesUpdates);
    }

    [Fact]
    public void TheListFollowsTheDetectedComponents()
    {
        var rows = _editor.Components;

        Publish(Cpu, Ram);
        Assert.Same(rows, _editor.Components);

        Publish(Cpu);
        Assert.False(Assert.Single(_editor.Components).CanChange);
    }

    [Fact]
    public void OpacityIsAppliedAndSaved()
    {
        _editor.OpacityPercent = 45;
        _editor.Apply();
        _editor.OpacityPercent = 45;
        _editor.Apply();

        Assert.Equal(45, _bar.OpacityPercent);
        Assert.Equal(45, Assert.Single(_store.Saved).OpacityPercent);
    }

    [Fact]
    public void ChoosingAnAnchorIsAppliedAndSavedOnce()
    {
        Assert.Equal([false, true, false], _editor.Anchors.Select(row => row.IsChosen));

        _editor.Anchors[2].IsChosen = true;
        _editor.Anchors[2].IsChosen = true;
        _editor.Anchors[1].IsChosen = false;
        _editor.Apply();

        Assert.Equal([false, false, true], _editor.Anchors.Select(row => row.IsChosen));
        Assert.Equal(BarAnchor.TopRight, Assert.Single(_store.Saved).Placement.ChosenAnchor);
        Assert.Equal(BarAnchor.TopRight, _bar.Placement!.ChosenAnchor);
    }

    [Fact]
    public void NoAnchorIsChosenAfterMovingTheBarByHand()
    {
        Assert.True(BarPosition.TryCreate(5, 6, out var position));
        _bar.Dropped = new ChosenPlace("monitor-1", position);
        _controller.Execute(BarCommand.Move);
        _controller.Execute(BarCommand.Fix);

        Assert.True(_editor.IsPlacedByHand);
        Assert.All(_editor.Anchors, row => Assert.False(row.IsChosen));

        _editor.Anchors[1].IsChosen = true;

        Assert.False(_editor.IsPlacedByHand);
        Assert.NotEmpty(_store.Saved[^1].Placement.Positions);
        _editor.Apply();
        Assert.Empty(_store.Saved[^1].Placement.Positions);
    }

    [Fact]
    public void WhileMovingNoAnchorIsChosenSoThePreviousOneCanBePressed()
    {
        _controller.Execute(BarCommand.Move);

        Assert.All(_editor.Anchors, row => Assert.False(row.IsChosen));
        Assert.False(_editor.IsPlacedByHand);

        _editor.Anchors[1].IsChosen = true;
        Assert.True(_bar.IsMovable);
        _editor.Apply();

        Assert.False(_bar.IsMovable);
        Assert.True(_editor.Anchors[1].IsChosen);
        Assert.Equal(BarAnchor.TopCenter, _bar.Placement!.ChosenAnchor);
    }

    [Fact]
    public void FixingWithoutDraggingChoosesThePreviousAnchorAgain()
    {
        _controller.Execute(BarCommand.Move);
        _controller.Execute(BarCommand.Fix);

        Assert.True(_editor.Anchors[1].IsChosen);
        Assert.Empty(_store.Saved);
    }

    [Fact]
    public void TheWindowOffersTheAnchorsAndAppliesTheOneThatIsPressed()
    {
        var (names, chosen) = StaThread.Run(() =>
        {
            var window = new SettingsWindow(_controller, _startup) { ShowActivated = false };
            window.Show();
            window.UpdateLayout();
            var buttons = FindRadioButtons(window).ToList();
            buttons[0].IsChecked = true;
            buttons[2].IsChecked = true;
            var savedBefore = _store.Saved.Count;
            window.ApplyButton.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
            Assert.Equal(0, savedBefore);
            Assert.False(window.ApplyButton.IsEnabled);
            var result = (
                buttons.Select(button => (string)button.Content).ToList(),
                buttons.Select(button => button.IsChecked == true).ToList());
            window.Close();

            return result;
        });

        Assert.Equal(["Izquierda superior", "Centro superior", "Derecha superior"], names);
        Assert.Equal([false, false, true], chosen);
        Assert.Equal(BarAnchor.TopRight, Assert.Single(_store.Saved).Placement.Anchor);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void OpacityOutsideItsRangeIsRejected(int percent)
    {
        _editor.OpacityPercent = percent;

        Assert.Equal(100, _editor.OpacityPercent);
        Assert.False(_editor.CanApply);
        Assert.Empty(_store.Saved);
    }

    [Fact]
    public void ChangesWhileHiddenDoNotShowTheBar()
    {
        _controller.Execute(BarCommand.Hide);

        _editor.Components[0].IsVisible = false;
        _editor.Apply();
        Assert.Null(_bar.Shown);

        _controller.Execute(BarCommand.Show);
        Assert.Equal("RAM", Assert.Single(_bar.Shown!).Name);
    }

    [Fact]
    public void AFailedSaveIsShownUntilOneWorks()
    {
        _store.Failure = new IOException();
        _editor.OpacityPercent = 50;
        _editor.Apply();
        Assert.True(_editor.HasUnsavedChanges);
        Assert.Equal(50, _bar.OpacityPercent);

        _store.Failure = null;
        _editor.OpacityPercent = 60;
        _editor.Apply();
        Assert.False(_editor.HasUnsavedChanges);
    }

    [Fact]
    public void TheStartWithWindowsIsChangedAndAFailureIsShown()
    {
        _editor.StartsWithWindows = true;
        Assert.False(_startup.Current);
        _editor.Apply();
        Assert.True(_startup.Current);
        Assert.False(_editor.HasStartupFailure);

        _startup.Fails = true;
        _editor.StartsWithWindows = false;
        _editor.Apply();
        Assert.True(_startup.Current);
        Assert.True(_editor.HasStartupFailure);
        Assert.True(_editor.CanApply);

        _startup.Fails = false;
        _editor.Apply();
        Assert.False(_startup.Current);
        Assert.False(_editor.HasStartupFailure);
        Assert.Empty(_store.Saved);
    }

    [Fact]
    public void ClosingTheWindowDiscardsWhatWasNotApplied()
    {
        StaThread.Run(() =>
        {
            var window = new SettingsWindow(_controller, _startup) { ShowActivated = false };
            window.Show();
            var editor = (SettingsEditor)window.DataContext;
            Assert.False(window.ApplyButton.IsEnabled);
            editor.Thresholds[0].HighText = "30";
            window.OpacitySlider.Value = 55;
            editor.StartsWithWindows = true;
            Assert.True(window.ApplyButton.IsEnabled);
            window.Close();

            return true;
        });

        Assert.Same(_store.Current.Settings, _controller.Settings);
        Assert.Empty(_store.Saved);
        Assert.False(_startup.Current);
    }

    private static IEnumerable<RadioButton> FindRadioButtons(DependencyObject parent)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);

            if (child is RadioButton button)
            {
                yield return button;
            }

            foreach (var nested in FindRadioButtons(child))
            {
                yield return nested;
            }
        }
    }

    private void WriteUsage(string high, string critical)
    {
        var row = _editor.Thresholds[0];
        row.HighText = high;
        row.CriticalText = critical;
    }

    private void Publish(params Component[] components)
    {
        _controller.Publish(new Snapshot(
        [
            .. components.Select(component => ComponentMeasurement.Active(
                component,
                Reading.FromUsagePercent(50),
                Reading.Unsupported)),
        ],
        NetworkStatus.Disconnected));
    }
}
