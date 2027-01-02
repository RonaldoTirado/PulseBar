using Pulsebar.Core.Settings;
using Pulsebar.Events;

namespace Pulsebar.Bar;

internal sealed class TaskbarKeeper(
    IExplorer explorer,
    EventReporter events,
    TimeProvider clock,
    Func<TimeSpan, Task> wait,
    Action giveUp,
    Action<TaskbarBackground> reportShown) : ITaskbar
{
    public const int MaximumAttempts = 10;

    public static readonly TimeSpan RepeatedCloseLimit = TimeSpan.FromMinutes(1);

    private static readonly TimeSpan RetryInterval = TimeSpan.FromSeconds(1);

    private TaskbarBackground _wanted = TaskbarBackground.Normal;
    private TaskbarBackground _shown = TaskbarBackground.Normal;
    private TaskbarBackground? _applied;
    private int? _changedProcess;
    private long? _lastClose;
    private bool _hasFailed;

    public Task Work { get; private set; } = Task.CompletedTask;

    public void SetBackground(TaskbarBackground background)
    {
        if (background != _wanted || _hasFailed)
        {
            _wanted = background;
            Work = ApplyAfterAsync(Work);
        }
    }

    public void Recheck()
    {
        if (_wanted != TaskbarBackground.Normal)
        {
            Work = ApplyAfterAsync(Work);
        }
    }

    private async Task ApplyAfterAsync(Task previous)
    {
        await previous;
        _hasFailed = false;

        for (var attempt = 1; attempt <= MaximumAttempts; attempt++)
        {
            if (attempt > 1)
            {
                await wait(RetryInterval);
            }

            if (await TryFinishAsync())
            {
                return;
            }
        }

        _hasFailed = true;

        if (_wanted != TaskbarBackground.Normal)
        {
            SetShown(TaskbarBackground.Normal);
        }

        events.ReportFailedTaskbar();
    }

    private async Task<bool> TryFinishAsync()
    {
        var wanted = _wanted;
        var process = explorer.FindProcess();

        if (wanted == TaskbarBackground.Normal && !IsChangeAlive(process))
        {
            _changedProcess = null;
            SetShown(wanted);
            return true;
        }

        if (process is not { } current)
        {
            return false;
        }

        var isChanged = current == _changedProcess;

        if (isChanged && _applied == wanted)
        {
            return true;
        }

        if (_changedProcess is not null && !isChanged && HasClosedAgain())
        {
            GiveUp();
            return true;
        }

        _changedProcess = current;
        _applied = null;

        if (!await Task.Run(() => TryReplace(current, wanted, isChanged)))
        {
            return false;
        }

        _applied = wanted;
        _changedProcess = wanted == TaskbarBackground.Normal ? null : current;
        SetShown(wanted);

        return true;
    }

    private bool IsChangeAlive(int? process)
    {
        return _changedProcess is { } changed && (process == changed || explorer.IsRunning(changed));
    }

    private bool TryReplace(int process, TaskbarBackground wanted, bool isChanged)
    {
        var isReady = wanted == TaskbarBackground.Normal
            || !isChanged
            || explorer.TryApply(process, TaskbarBackground.Normal);

        return isReady && explorer.TryApply(process, wanted);
    }

    private bool HasClosedAgain()
    {
        var isRepeated = _lastClose is { } last && clock.GetElapsedTime(last) < RepeatedCloseLimit;
        _lastClose = clock.GetTimestamp();

        return isRepeated;
    }

    private void SetShown(TaskbarBackground background)
    {
        if (_shown != background)
        {
            _shown = background;
            reportShown(background);
        }
    }

    private void GiveUp()
    {
        _wanted = TaskbarBackground.Normal;
        _changedProcess = null;
        _lastClose = null;
        SetShown(TaskbarBackground.Normal);
        events.ReportUnstableTaskbar();
        giveUp();
    }
}
