namespace Pulsebar.Bar;

internal interface IStartup
{
    bool IsEnabled();

    bool TrySet(bool isEnabled);
}
