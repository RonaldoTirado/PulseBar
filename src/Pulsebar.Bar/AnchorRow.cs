using Pulsebar.Core.Settings;

namespace Pulsebar.Bar;

internal sealed class AnchorRow(BarAnchor anchor, string name, SettingsEditor editor) : ObservableModel
{
    private bool _isChosen;

    public string Name => name;

    public bool IsChosen
    {
        get => _isChosen;
        set
        {
            if (value && !_isChosen)
            {
                editor.ChooseAnchor(anchor);
            }
        }
    }

    public void Refresh(BarAnchor? chosen)
    {
        Set(ref _isChosen, chosen == anchor, nameof(IsChosen));
    }
}
