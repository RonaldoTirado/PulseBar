namespace Pulsebar.Core.Centering;

public sealed class ShiftTaps(TimeProvider clock)
{
    public const int Required = 3;

    public static readonly TimeSpan Limit = TimeSpan.FromSeconds(1);

    private readonly Queue<long> _taps = new();
    private long? _pressedAt;
    private long _lastDown;

    public bool Complete(KeyInput input)
    {
        switch (input)
        {
            case KeyInput.ShiftDown:
                Press();
                return false;
            case KeyInput.ShiftUp:
                return FinishTap();
            default:
                Reset();
                return false;
        }
    }

    public void Reset()
    {
        _taps.Clear();
        _pressedAt = null;
    }

    private void Press()
    {
        var isRepeated = _pressedAt is not null && clock.GetElapsedTime(_lastDown) <= Limit;
        _lastDown = clock.GetTimestamp();

        if (!isRepeated)
        {
            _pressedAt = _lastDown;
        }
    }

    private bool FinishTap()
    {
        if (_pressedAt is not { } pressedAt)
        {
            return false;
        }

        _pressedAt = null;
        _taps.Enqueue(pressedAt);

        while (_taps.TryPeek(out var oldest) && clock.GetElapsedTime(oldest) > Limit)
        {
            _taps.Dequeue();
        }

        if (_taps.Count < Required)
        {
            return false;
        }

        Reset();

        return true;
    }
}
