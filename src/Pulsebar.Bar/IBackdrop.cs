using System.Windows.Media;

namespace Pulsebar.Bar;

internal interface IBackdrop
{
    bool TryBlur(nint window, Color tint, bool isRounded);

    void Remove(nint window);
}
