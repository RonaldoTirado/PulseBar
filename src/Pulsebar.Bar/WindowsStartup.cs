using System.IO;
using System.Security;
using Microsoft.Win32;
using Pulsebar.Events;

namespace Pulsebar.Bar;

internal sealed class WindowsStartup(string rootPath, string executablePath, EventReporter events) : IStartup
{
    private const string UserRootPath = @"Software\Microsoft\Windows\CurrentVersion";
    private const string RunPath = "Run";
    private const string ApprovalPath = @"Explorer\StartupApproved\Run";
    private const string EntryName = "pulsebar";
    private const int DisabledFlag = 1;

    private readonly string _command = $"\"{executablePath}\"";

    public static WindowsStartup ForCurrentUser(EventReporter events)
    {
        return new WindowsStartup(UserRootPath, Environment.ProcessPath!, events);
    }

    public bool IsEnabled()
    {
        try
        {
            return string.Equals(Read(RunPath) as string, _command, StringComparison.OrdinalIgnoreCase)
                && !IsDisabledInWindows();
        }
        catch (Exception exception) when (IsRegistryFailure(exception))
        {
            events.ReportFailedStartupSetting(exception);
            return false;
        }
    }

    public bool TrySet(bool isEnabled)
    {
        try
        {
            if (isEnabled)
            {
                using var run = Registry.CurrentUser.CreateSubKey(GetPath(RunPath));
                run.SetValue(EntryName, _command, RegistryValueKind.String);
            }
            else
            {
                Delete(RunPath);
            }

            Delete(ApprovalPath);

            return true;
        }
        catch (Exception exception) when (IsRegistryFailure(exception))
        {
            events.ReportFailedStartupSetting(exception);
            return false;
        }
    }

    private static bool IsRegistryFailure(Exception exception)
    {
        return exception is UnauthorizedAccessException or SecurityException or IOException;
    }

    private bool IsDisabledInWindows()
    {
        return Read(ApprovalPath) is byte[] { Length: > 0 } approval && (approval[0] & DisabledFlag) != 0;
    }

    private object? Read(string path)
    {
        using var key = Registry.CurrentUser.OpenSubKey(GetPath(path));

        return key?.GetValue(EntryName);
    }

    private void Delete(string path)
    {
        using var key = Registry.CurrentUser.OpenSubKey(GetPath(path), writable: true);
        key?.DeleteValue(EntryName, throwOnMissingValue: false);
    }

    private string GetPath(string path)
    {
        return $@"{rootPath}\{path}";
    }
}
