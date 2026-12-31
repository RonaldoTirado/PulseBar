namespace Pulsebar.Core.Centering;

public static class CenteredSpan
{
    public static int GetStart(int areaStart, int areaLength, int length)
    {
        return areaStart + Math.Max(0, (areaLength - length) / 2);
    }
}
