namespace Pulsebar.Core.Settings;

public enum SettingsLoadStatus
{
    Loaded,
    Missing,
    PartiallyInvalid,
    Damaged,
    Unreadable,
}
