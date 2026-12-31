namespace Pulsebar.Bar;

internal interface IMeasuring
{
    void ReadInternet(bool isEnabled);

    void Pause();

    void Resume();
}
