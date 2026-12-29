using Pulsebar.Core.Measurements;

namespace Pulsebar.Bar;

internal sealed class ComponentRow(Component component, SettingsEditor editor) : ObservableModel
{
    private bool _isVisible;
    private bool _canChange;

    public Component Component => component;

    public string Name => component.Name;

    public bool CanChange
    {
        get => _canChange;
        private set => Set(ref _canChange, value);
    }

    public bool IsVisible
    {
        get => _isVisible;
        set => editor.SetVisibility(component, value);
    }

    public void Refresh(bool isVisible, bool canChange)
    {
        Set(ref _isVisible, isVisible, nameof(IsVisible));
        CanChange = canChange;
    }
}
