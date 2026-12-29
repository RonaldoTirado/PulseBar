using Pulsebar.Core.Settings;

namespace Pulsebar.Bar.Tests;

internal sealed class FakeSettingsStore : ISettingsStore
{
    public List<BarSettings> Saved { get; } = [];

    public LoadedSettings Current { get; set; } = new(BarSettings.Default, SettingsLoadStatus.Missing);

    public Exception? Failure { get; set; }

    public LoadedSettings Load()
    {
        return Current;
    }

    public void Save(BarSettings settings)
    {
        if (Failure is not null)
        {
            throw Failure;
        }

        Saved.Add(settings);
    }
}
