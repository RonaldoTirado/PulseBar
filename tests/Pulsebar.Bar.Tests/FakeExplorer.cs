using Pulsebar.Core.Settings;

namespace Pulsebar.Bar.Tests;

internal sealed class FakeExplorer : IExplorer
{
    public int? Process { get; set; } = 1;

    public int Failures { get; set; }

    public Action? Applying { get; set; }

    public List<(int Process, TaskbarBackground Background)> Requests { get; } = [];

    public int? FindProcess()
    {
        return Process;
    }

    public HashSet<int> Unreachable { get; } = [];

    public bool IsRunning(int processId)
    {
        return processId == Process || Unreachable.Contains(processId);
    }

    public bool TryApply(int processId, TaskbarBackground background)
    {
        Requests.Add((processId, background));
        Applying?.Invoke();

        return Failures-- <= 0;
    }
}
