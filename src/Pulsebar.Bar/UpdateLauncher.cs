using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using Pulsebar.Events;
using Pulsebar.Updates;

namespace Pulsebar.Bar;

internal sealed class UpdateLauncher(Action<string> open, EventReporter events)
{
    private const int CancelledByUser = 1223;
    private const string OnlyProgress = "/SILENT";
    private const string AsAdministrator = "runas";

    private Task _work = Task.CompletedTask;

    public static void OpenWithWindows(string path)
    {
        using var process = Process.Start(new ProcessStartInfo(path, OnlyProgress)
        {
            UseShellExecute = true,
            Verb = AsAdministrator,
        });
    }

    public Task LaunchAsync(Installer offered)
    {
        if (_work.IsCompleted)
        {
            _work = Task.Run(() => CheckAndOpenAsync(offered));
        }

        return _work;
    }

    private async Task CheckAndOpenAsync(Installer offered)
    {
        try
        {
            using var installer = await Installer
                .OpenAsync(offered.Path, offered.Release, CancellationToken.None)
                .ConfigureAwait(false)
                ?? throw new InvalidDataException("The installer changed after it was offered.");
            open(installer.Path);
        }
        catch (Win32Exception exception) when (exception.NativeErrorCode == CancelledByUser)
        {
            return;
        }
        catch (Exception exception) when (exception is Win32Exception or IOException or UnauthorizedAccessException or InvalidDataException)
        {
            events.ReportFailedUpdateLaunch(exception);
        }
    }
}
