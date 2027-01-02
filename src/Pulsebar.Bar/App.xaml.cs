using System.Windows;
using System.Windows.Threading;
using Pulsebar.Core.Settings;
using Pulsebar.Events;
using Pulsebar.Storage;
using Pulsebar.Updates;

namespace Pulsebar.Bar;

internal sealed partial class App : Application, IBarShell, IDisposable
{
    private const string StartWithWindowsArgument = "--start-with-windows";
    private const string SingleInstanceName = @"Local\pulsebar";

    private static readonly TimeSpan ClockInterval = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan StopTimeout = TimeSpan.FromSeconds(3);

    private readonly EventReporter _events = new(new WindowsEventWriter(), TimeProvider.System);
    private readonly CancellationTokenSource _stopping = new();
    private readonly DispatcherTimer _clock = new() { Interval = ClockInterval };
    private readonly WindowsExplorer _explorer = new();
    private readonly Mutex _singleInstance = new(initiallyOwned: false, SingleInstanceName);
    private BarController? _controller;
    private TrayIcon? _trayIcon;
    private ShiftGesture? _gesture;
    private GitHubReleases? _gitHub;
    private InstallerStore? _installers;
    private UpdateSearch? _updates;
    private UpdateLauncher? _launcher;
    private Installer? _offeredInstaller;
    private SettingsWindow? _settingsWindow;
    private AboutWindow? _aboutWindow;
    private Task _measuring = Task.CompletedTask;

    public void Dispose()
    {
        _trayIcon?.Dispose();
        _gesture?.Dispose();
        _updates?.Dispose();
        _installers?.Dispose();
        _gitHub?.Dispose();
        _stopping.Dispose();
        _explorer.Dispose();
        _singleInstance.Dispose();
    }

    void IBarShell.OpenSettings()
    {
        if (_settingsWindow is null)
        {
            _settingsWindow = new SettingsWindow(_controller!, WindowsStartup.ForCurrentUser(_events));
            _settingsWindow.Closed += (_, _) => _settingsWindow = null;
            _settingsWindow.Show();
        }

        _settingsWindow.Activate();
    }

    void IBarShell.OpenAbout()
    {
        if (_aboutWindow is null)
        {
            _aboutWindow = new AboutWindow(AppVersion.Current);
            _aboutWindow.Closed += (_, _) => _aboutWindow = null;
            _aboutWindow.Show();
        }

        _aboutWindow.Activate();
    }

    void IBarShell.InstallUpdate()
    {
        if (_offeredInstaller is not null)
        {
            _launcher!.LaunchAsync(_offeredInstaller);
        }
    }

    void IBarShell.Exit()
    {
        _settingsWindow?.Close();
        Shutdown();
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += OnUnhandledException;

        if (e.Args.Contains(StartWithWindowsArgument, StringComparer.Ordinal))
        {
            WindowsStartup.ForCurrentUser(_events).TrySet(isEnabled: true);
        }

        if (!IsOnlyInstance())
        {
            Shutdown();
            return;
        }

        var store = JsonSettingsStore.ForCurrentUser();
        var loaded = LoadSettings(store);
        var sources = MeasurementSources.Create(_events);
        var loop = new MeasurementLoop(
            sources,
            new GuardedNetwork(new WindowsNetwork(), _events, NetworkTimeouts.Default),
            PublishFromBackground,
            _events,
            MeasurementLoop.DefaultInterval);
        loop.ReadInternet(loaded.Settings.ShowsInternet);
        var taskbar = new TaskbarKeeper(_explorer, _events, TimeProvider.System, Task.Delay, RestoreTaskbar, ShowTaskbar);
        _gesture = new ShiftGesture(ActiveWindow.Center, _events, TimeProvider.System);
        _gitHub = new GitHubReleases();
        _installers = InstallerStore.ForCurrentUser(_gitHub);
        _launcher = new UpdateLauncher(UpdateLauncher.OpenWithWindows, _events);
        _updates = new UpdateSearch(
            _gitHub,
            _installers,
            AppVersion.Current.ToVersion(),
            _events,
            TimeProvider.System,
            Task.Delay,
            OfferFromBackground);
        var controller = new BarController(
            new BarWindow(
                loaded.Settings,
                OverlayWindow.FindPointer,
                new TopEdgeReservation(),
                WindowsTheme.Read,
                new WindowsBackdrop()),
            loop,
            store,
            loaded,
            _events,
            shell: this,
            taskbar,
            _gesture,
            _updates,
            WindowsClock.Read);
        _controller = controller;
        _trayIcon = new TrayIcon(
            () => controller.Commands,
            controller.GetText,
            controller.IsChecked,
            controller.Execute,
            taskbar.Recheck,
            _events);
        taskbar.SetBackground(loaded.Settings.TaskbarBackground);
        _gesture.SetEnabled(loaded.Status != SettingsLoadStatus.Unreadable && loaded.Settings.CentersWindow);

        if (loaded.Status != SettingsLoadStatus.Unreadable)
        {
            _updates.SetEnabled(loaded.Settings.SearchesUpdates);
        }

        _clock.Tick += (_, _) => controller.RefreshDateTime();
        _clock.Start();
        _measuring = Task.Run(() => MeasureAsync(sources, loop));
    }

    protected override void OnExit(ExitEventArgs e)
    {
        try
        {
            _clock.Stop();
            _stopping.Cancel();
            _updates?.Dispose();
            Task.WaitAll([_measuring, _updates?.Work ?? Task.CompletedTask], StopTimeout);
        }
        catch (AggregateException exception)
        {
            _events.ReportBarFailure(exception.InnerException ?? exception);
        }

        _events.Flush();
        Dispose();
        base.OnExit(e);
    }

    private async Task MeasureAsync(MeasurementSources sources, MeasurementLoop loop)
    {
        using (sources)
        {
            await loop.RunAsync(_stopping.Token).ConfigureAwait(false);
        }
    }

    private bool IsOnlyInstance()
    {
        try
        {
            return _singleInstance.WaitOne(TimeSpan.Zero);
        }
        catch (AbandonedMutexException)
        {
            return true;
        }
    }

    private LoadedSettings LoadSettings(JsonSettingsStore store)
    {
        var loaded = store.Load();

        if (loaded.Status is not (SettingsLoadStatus.Loaded or SettingsLoadStatus.Missing))
        {
            _events.ReportInvalidSettings(loaded.Status);
        }

        return loaded;
    }

    private void RestoreTaskbar()
    {
        _controller?.TryChange(settings => settings.WithTaskbarBackground(TaskbarBackground.Normal));
    }

    private void ShowTaskbar(TaskbarBackground background)
    {
        _controller?.ShowTaskbar(background);
    }

    private void PublishFromBackground(Snapshot snapshot)
    {
        Dispatcher.BeginInvoke(() => _controller?.Publish(snapshot));
    }

    private void OfferFromBackground(Installer? installer)
    {
        Dispatcher.BeginInvoke(() =>
        {
            _offeredInstaller = installer;
            _controller?.OfferUpdate(installer?.Release.Version);
        });
    }

    private void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        _events.ReportBarFailure(e.Exception);
        e.Handled = true;
        Shutdown(exitCode: 1);
    }
}
