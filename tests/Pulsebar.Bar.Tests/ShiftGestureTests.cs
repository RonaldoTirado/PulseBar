using System.Runtime.InteropServices;
using Pulsebar.Core.Centering;
using Pulsebar.Events;

namespace Pulsebar.Bar.Tests;

public partial class ShiftGestureTests
{
    private const ushort Mouse = 2;
    private const ushort Keyboard = 6;

    [Fact]
    public void TheKeyboardIsReceivedOnlyWhileEnabled()
    {
        var received = Run((gesture, _) =>
        {
            var before = GetReceived();
            gesture.SetEnabled(true);
            var enabled = GetReceived();
            gesture.SetEnabled(false);

            return (before, enabled, GetReceived());
        });

        Assert.Empty(received.before);
        Assert.Equal([Keyboard], received.enabled);
        Assert.Empty(received.Item3);
    }

    [Fact]
    public void ClosingStopsReceivingEverything()
    {
        var received = Run((gesture, _) =>
        {
            gesture.SetEnabled(true);
            gesture.Handle(KeyInput.ShiftDown);
            gesture.Dispose();

            return GetReceived();
        });

        Assert.Empty(received);
    }

    [Theory]
    [InlineData(KeyInput.Other)]
    [InlineData(KeyInput.ShiftUp)]
    public void TheMouseIsReceivedOnlyDuringTheGesture(KeyInput last)
    {
        var (during, after) = Run((gesture, _) =>
        {
            gesture.SetEnabled(true);
            Tap(gesture);
            Tap(gesture);
            gesture.Handle(KeyInput.ShiftDown);
            var during = GetReceived();
            gesture.Handle(last);

            return (during, GetReceived());
        });

        Assert.Equal([Mouse, Keyboard], during);
        Assert.Equal([Keyboard], after);
    }

    [Fact]
    public void ThreeTapsCompleteTheGestureOnceAndOnlyWhileEnabled()
    {
        var counts = Run((gesture, count) =>
        {
            TapThreeTimes(gesture);
            var disabled = count();
            gesture.SetEnabled(true);
            TapThreeTimes(gesture);
            var enabled = count();
            Tap(gesture);
            Tap(gesture);
            gesture.SetEnabled(false);
            gesture.SetEnabled(true);
            Tap(gesture);

            return (disabled, enabled, count());
        });

        Assert.Equal((0, 1, 1), counts);
    }

    private static T Run<T>(Func<ShiftGesture, Func<int>, T> action)
    {
        return StaThread.Run(() =>
        {
            var completed = 0;
            var events = new EventReporter(new FakeEventWriter(), TimeProvider.System);
            using var gesture = new ShiftGesture(() => completed++, events, new FakeClock());

            return action(gesture, () => completed);
        });
    }

    private static void TapThreeTimes(ShiftGesture gesture)
    {
        Tap(gesture);
        Tap(gesture);
        Tap(gesture);
    }

    private static void Tap(ShiftGesture gesture)
    {
        gesture.Handle(KeyInput.ShiftDown);
        gesture.Handle(KeyInput.ShiftUp);
    }

    private static ushort[] GetReceived()
    {
        var devices = new InputDevice[8];
        var count = devices.Length;
        var found = GetRegisteredRawInputDevices(devices, ref count, Marshal.SizeOf<InputDevice>());

        return [.. devices.Take(found).Select(device => device.Usage).Order()];
    }

    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial int GetRegisteredRawInputDevices([Out] InputDevice[] devices, ref int count, int size);

    [StructLayout(LayoutKind.Sequential)]
    private struct InputDevice
    {
        public ushort Page;
        public ushort Usage;
        public int Flags;
        public nint Window;
    }
}
