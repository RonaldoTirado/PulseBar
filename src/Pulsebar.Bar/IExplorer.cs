using Pulsebar.Core.Settings;

namespace Pulsebar.Bar;

internal interface IExplorer
{
    int? FindProcess();

    bool IsRunning(int processId);

    bool TryApply(int processId, TaskbarBackground background);
}
