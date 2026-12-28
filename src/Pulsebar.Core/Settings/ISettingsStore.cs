namespace Pulsebar.Core.Settings;

public interface ISettingsStore
{
    LoadedSettings Load();

    void Save(BarSettings settings);
}
