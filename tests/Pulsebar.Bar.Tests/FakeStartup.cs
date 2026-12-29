namespace Pulsebar.Bar.Tests;

internal sealed class FakeStartup : IStartup
{
    public bool Current { get; set; }

    public bool Fails { get; set; }

    public bool IsEnabled()
    {
        return Current;
    }

    public bool TrySet(bool isEnabled)
    {
        if (!Fails)
        {
            Current = isEnabled;
        }

        return !Fails;
    }
}
