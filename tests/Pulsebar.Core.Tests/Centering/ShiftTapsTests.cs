using Pulsebar.Core.Centering;

namespace Pulsebar.Core.Tests.Centering;

public class ShiftTapsTests
{
    private readonly ManualClock _clock = new();
    private readonly ShiftTaps _taps;

    public ShiftTapsTests()
    {
        _taps = new ShiftTaps(_clock);
    }

    [Fact]
    public void ThreeQuickTapsCompleteTheGestureAndStartOver()
    {
        Assert.Equal([false, false, true, false, false, true], TapTimes(6, held: 50, pause: 100));
    }

    [Theory]
    [InlineData(200, 200, true)]
    [InlineData(200, 201, false)]
    [InlineData(50, 500, false)]
    public void TheThreeTapsMustFitInOneSecond(int held, int pause, bool expected)
    {
        Assert.Equal(expected, TapTimes(3, held, pause)[^1]);
    }

    [Fact]
    public void ASlowFirstTapDoesNotSpoilTheNextThree()
    {
        Tap(50);
        Wait(900);

        Assert.Equal([false, false, true], TapTimes(3, held: 50, pause: 100));
    }

    [Fact]
    public void HoldingShiftCountsOnce()
    {
        for (var repetition = 0; repetition < 10; repetition++)
        {
            Assert.False(_taps.Complete(KeyInput.ShiftDown));
            Wait(30);
        }

        Assert.False(_taps.Complete(KeyInput.ShiftUp));
        Assert.Equal([false, true], TapTimes(2, held: 50, pause: 50));
    }

    [Fact]
    public void AnotherKeyBetweenTapsStartsTheCountAgain()
    {
        TapTimes(2, held: 50, pause: 50);
        Assert.False(_taps.Complete(KeyInput.Other));

        Assert.Equal([false, false, true], TapTimes(3, held: 50, pause: 50));
    }

    [Fact]
    public void WritingCapitalLettersNeverCompletesTheGesture()
    {
        for (var letter = 0; letter < 10; letter++)
        {
            Assert.False(_taps.Complete(KeyInput.ShiftDown));
            Assert.False(_taps.Complete(KeyInput.Other));
            Assert.False(_taps.Complete(KeyInput.ShiftUp));
            Wait(20);
        }
    }

    [Fact]
    public void AReleaseWithoutItsPressIsIgnored()
    {
        for (var release = 0; release < 5; release++)
        {
            Assert.False(_taps.Complete(KeyInput.ShiftUp));
        }
    }

    [Fact]
    public void APressWhoseReleaseNeverArrivedDoesNotSpoilTheNextTaps()
    {
        _taps.Complete(KeyInput.ShiftDown);
        Wait(5000);

        Assert.Equal([false, false, true], TapTimes(3, held: 50, pause: 50));
    }

    [Fact]
    public void ALongHoldIsNotAQuickTap()
    {
        for (var repetition = 0; repetition < 50; repetition++)
        {
            _taps.Complete(KeyInput.ShiftDown);
            Wait(30);
        }

        _taps.Complete(KeyInput.ShiftUp);
        Assert.Equal([false, false], TapTimes(2, held: 50, pause: 50));
    }

    [Fact]
    public void ResettingForgetsThePreviousTaps()
    {
        TapTimes(2, held: 50, pause: 50);
        _taps.Reset();

        Assert.False(Tap(50));
    }

    private bool[] TapTimes(int count, int held, int pause)
    {
        var results = new bool[count];

        for (var tap = 0; tap < count; tap++)
        {
            if (tap > 0)
            {
                Wait(pause);
            }

            results[tap] = Tap(held);
        }

        return results;
    }

    private bool Tap(int held)
    {
        _taps.Complete(KeyInput.ShiftDown);
        Wait(held);

        return _taps.Complete(KeyInput.ShiftUp);
    }

    private void Wait(int milliseconds)
    {
        _clock.Advance(TimeSpan.FromMilliseconds(milliseconds));
    }

    private sealed class ManualClock : TimeProvider
    {
        private long _ticks;

        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        public void Advance(TimeSpan elapsed)
        {
            _ticks += elapsed.Ticks;
        }

        public override long GetTimestamp()
        {
            return _ticks;
        }
    }
}
