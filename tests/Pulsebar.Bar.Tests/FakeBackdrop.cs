using System.Windows.Media;

namespace Pulsebar.Bar.Tests;

internal sealed class FakeBackdrop : IBackdrop
{
    public bool IsRejected { get; init; }

    public int RequestCount { get; private set; }

    public (Color Tint, bool IsRounded)? Blur { get; private set; }

    public bool TryBlur(nint window, Color tint, bool isRounded)
    {
        RequestCount++;
        Blur = IsRejected ? null : (tint, isRounded);

        return !IsRejected;
    }

    public void Remove(nint window)
    {
        Blur = null;
    }
}
