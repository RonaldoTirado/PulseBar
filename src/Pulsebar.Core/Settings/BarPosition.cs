using System.Diagnostics.CodeAnalysis;

namespace Pulsebar.Core.Settings;

public sealed record BarPosition
{
    public const int Maximum = 32767;

    private BarPosition(int left, int top)
    {
        Left = left;
        Top = top;
    }

    public int Left { get; }

    public int Top { get; }

    public static bool TryCreate(int left, int top, [NotNullWhen(true)] out BarPosition? position)
    {
        var isValid = left is >= 0 and <= Maximum && top is >= 0 and <= Maximum;

        position = isValid ? new BarPosition(left, top) : null;

        return isValid;
    }
}
