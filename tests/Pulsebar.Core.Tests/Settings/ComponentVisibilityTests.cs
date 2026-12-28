using Pulsebar.Core.Measurements;
using Pulsebar.Core.Settings;

namespace Pulsebar.Core.Tests.Settings;

public class ComponentVisibilityTests
{
    private static readonly Component Cpu = new(ComponentKind.Cpu, "cpu", "CPU");
    private static readonly Component Nvidia = new(ComponentKind.Gpu, "gpu-1", "GTX 1050");
    private static readonly Component Intel = new(ComponentKind.Gpu, "gpu-2", "UHD 630");

    [Fact]
    public void OneGpuCanBeHiddenWhileTheOtherStaysVisible()
    {
        Component[] detected = [Cpu, Nvidia, Intel];

        Assert.True(ComponentVisibility.AllVisible.TryHide(Intel, detected, out var updated));

        Assert.Equal([Cpu, Nvidia], updated.SelectVisible(detected));
    }

    [Fact]
    public void TheLastVisibleComponentCannotBeHidden()
    {
        Component[] detected = [Cpu, Nvidia];
        var visibility = ComponentVisibility.FromHiddenIds([Nvidia.Id]);

        Assert.False(visibility.TryHide(Cpu, detected, out var updated));

        Assert.Null(updated);
        Assert.Equal([Cpu], visibility.SelectVisible(detected));
    }

    [Fact]
    public void AHiddenComponentCanBeShownAgain()
    {
        Component[] detected = [Cpu, Intel];

        var visibility = ComponentVisibility.FromHiddenIds([Intel.Id]).Show(Intel, detected);

        Assert.Equal(detected, visibility.SelectVisible(detected));
    }

    [Fact]
    public void ANewComponentIsVisible()
    {
        var visibility = ComponentVisibility.FromHiddenIds([Intel.Id]);

        Assert.Equal([Cpu, Nvidia], visibility.SelectVisible([Cpu, Nvidia, Intel]));
    }

    [Fact]
    public void EverythingIsShownWhenTheOnlyVisibleComponentDisappears()
    {
        var visibility = ComponentVisibility.FromHiddenIds([Nvidia.Id, Intel.Id]);

        Assert.Equal([Nvidia, Intel], visibility.SelectVisible([Nvidia, Intel]));
    }

    [Fact]
    public void HidingWhileEverythingIsShownByFallbackHidesOnlyThatComponent()
    {
        Component[] detected = [Nvidia, Intel];
        var visibility = ComponentVisibility.FromHiddenIds([Nvidia.Id, Intel.Id]);

        Assert.True(visibility.TryHide(Intel, detected, out var updated));

        Assert.Equal([Nvidia], updated.SelectVisible(detected));
    }

    [Fact]
    public void ShowingAnAlreadyVisibleComponentChangesNothing()
    {
        Component[] detected = [Nvidia, Intel];
        var visibility = ComponentVisibility.FromHiddenIds([Nvidia.Id, Intel.Id]);

        Assert.Same(visibility, visibility.Show(Nvidia, detected));
    }

    [Fact]
    public void TheChoiceIsKeptForADisconnectedComponent()
    {
        var visibility = ComponentVisibility.FromHiddenIds([Intel.Id]);

        Assert.True(visibility.TryHide(Nvidia, [Cpu, Nvidia], out var updated));

        Assert.Equal([Cpu], updated.SelectVisible([Cpu, Nvidia, Intel]));
    }

    [Fact]
    public void NothingIsVisibleWhenNothingIsDetected()
    {
        Assert.Empty(ComponentVisibility.AllVisible.SelectVisible([]));
        Assert.False(ComponentVisibility.AllVisible.TryHide(Cpu, [], out _));
    }
}
