using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using Pulsebar.Core.Settings;

namespace Pulsebar.Bar;

internal sealed partial class WindowsExplorer : IExplorer, IDisposable
{
    private const int MaximumConnections = 10;
    private const int ConnectionNotFound = unchecked((int)0x80070490);

    private static readonly TimeSpan ApplyTimeout = TimeSpan.FromSeconds(2);
    private static readonly Guid SessionClass = new("2F7C1B64-9A3E-4D58-B107-6CE4528D3A91");

    private static readonly string ExplorerPath =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");

    private readonly string _libraryPath =
        Path.Combine(AppContext.BaseDirectory, $"Pulsebar.Taskbar.{AppVersion.Current.Number}.dll");

    private readonly EventWaitHandle _applied = new(
        initialState: false,
        EventResetMode.AutoReset,
        $@"Local\Pulsebar.Taskbar.Applied.{Environment.ProcessId}");

    public void Dispose()
    {
        _applied.Dispose();
    }

    public int? FindProcess()
    {
        var taskbar = FindWindowW("Shell_TrayWnd", null);

        return taskbar != 0 && GetWindowThreadProcessId(taskbar, out var processId) != 0 && IsExplorer(processId)
            ? processId
            : null;
    }

    public bool IsRunning(int processId)
    {
        try
        {
            using var process = Process.GetProcessById(processId);

            return !process.HasExited;
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            return false;
        }
        catch (Win32Exception)
        {
            return true;
        }
    }

    public bool TryApply(int processId, TaskbarBackground background)
    {
        _applied.Reset();

        var command = $"{GetName(background)}|{Environment.ProcessId}";
        var result = ConnectionNotFound;

        for (var number = 1; number <= MaximumConnections && result == ConnectionNotFound; number++)
        {
            result = InitializeXamlDiagnosticsEx(
                $"VisualDiagConnection{number}",
                processId,
                null,
                _libraryPath,
                SessionClass,
                command);
        }

        return result >= 0 && _applied.WaitOne(ApplyTimeout);
    }

    internal static string GetName(TaskbarBackground background)
    {
        return background switch
        {
            TaskbarBackground.Normal => "normal",
            TaskbarBackground.Transparent => "transparent",
            TaskbarBackground.Black => "black",
            _ => throw new ArgumentOutOfRangeException(nameof(background)),
        };
    }

    private static bool IsExplorer(int processId)
    {
        try
        {
            using var process = Process.GetProcessById(processId);

            return string.Equals(process.MainModule?.FileName, ExplorerPath, StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or Win32Exception)
        {
            return false;
        }
    }

    [LibraryImport("user32.dll", StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial nint FindWindowW(string className, string? title);

    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial int GetWindowThreadProcessId(nint window, out int processId);

    [LibraryImport("Windows.UI.Xaml.dll", StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial int InitializeXamlDiagnosticsEx(
        string connection,
        int processId,
        string? diagnosticsPath,
        string libraryPath,
        Guid type,
        string data);
}
