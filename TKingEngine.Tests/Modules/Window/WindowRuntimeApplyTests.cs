using Xunit;

using TKingEngine.API.Module.Window;

using TKingEngine.Mathematics.Albredo.Vector2;

using TKingEngine.Modules.Window.Mode.Registry;
using TKingEngine.Modules.Window.Mode.Specification;
using TKingEngine.Modules.Window.State;
using TKingEngine.Modules.Window.Transition;

namespace TKingEngine.Tests.Modules.Window;

public sealed class WindowRuntimeApplyTests
{
    [Fact]
    public void SameWindowModeIsANoOp()
    {
        var state = new WindowRuntimeState(
            new Vec2I<int>(1280, 720),
            WindowMode.Windowed
            );
        var driver = new RecordingDriver();
        var transition = new WindowTransition(
            state,
            new WindowBaseline(state.Size),
            WindowModeRegistry.Shared,
            driver
            );

        Assert.False(transition.Execute(WindowMode.Windowed));
        Assert.Equal(0, driver.ApplyCount);
        Assert.Equal(WindowMode.Windowed, state.Mode);
    }

    [Fact]
    public void ModeChangeIsAppliedByTheWindowOwner()
    {
        var state = new WindowRuntimeState(
            new Vec2I<int>(1280, 720),
            WindowMode.Windowed
            );
        var driver = new RecordingDriver();
        var transition = new WindowTransition(
            state,
            new WindowBaseline(state.Size),
            WindowModeRegistry.Shared,
            driver
            );

        Assert.True(transition.Execute(WindowMode.BorderlessWindowed));
        Assert.Equal(1, driver.ApplyCount);
        Assert.Equal(WindowMode.BorderlessWindowed, state.Mode);
    }

    [Fact]
    public void DirectFullscreenTransitionUsesTheCurrentWindowedBaseline()
    {
        var state = new WindowRuntimeState(
            new Vec2I<int>(1280, 720),
            WindowMode.Windowed
            );
        var baseline = new WindowBaseline(state.Size);
        var driver = new RecordingDriver();
        var transition = new WindowTransition(
            state,
            baseline,
            WindowModeRegistry.Shared,
            driver,
            () => baseline.Capture(
                new Vec2I<int>(173, 91),
                new Vec2I<int>(1473, 811),
                false
                )
            );

        Assert.True(transition.Execute(WindowMode.Fullscreen));
        Assert.Equal(new Vec2I<int>(1473, 811), driver.LastRestoredBaselineSize);
        Assert.Equal(new Vec2I<int>(173, 91), baseline.Position);
        Assert.False(baseline.Resizable);

        Assert.True(transition.Execute(WindowMode.Windowed));
        Assert.Equal(new Vec2I<int>(1473, 811), driver.LastRestoredBaselineSize);
    }

    [Fact]
    public void FailedFullscreenTransitionRestoresThePreviousMode()
    {
        var state = new WindowRuntimeState(
            new Vec2I<int>(1280, 720),
            WindowMode.Windowed
            );
        var driver = new RecordingDriver { ThrowOnApply = true };
        var transition = new WindowTransition(
            state,
            new WindowBaseline(state.Size),
            WindowModeRegistry.Shared,
            driver
            );

        Assert.Throws<InvalidOperationException>(
            () => transition.Execute(WindowMode.Fullscreen)
            );
        Assert.Equal(WindowMode.Windowed, driver.LastRestoredMode);
        Assert.Equal(WindowMode.Windowed, state.Mode);
    }

    private sealed class RecordingDriver : IWindowTransitionDriver
    {
        public int ApplyCount { get; private set; }
        public bool ThrowOnApply { get; init; }
        public WindowMode? LastRestoredMode { get; private set; }
        public Vec2I<int> LastRestoredBaselineSize { get; private set; }

        public void Reset(WindowModeSpecification current)
        {
        }

        public void RestoreBaseline(WindowBaseline baseline)
        {
            LastRestoredBaselineSize = baseline.Size;
        }

        public void Apply(WindowModeSpecification target, WindowBaseline baseline)
        {
            ApplyCount++;
            if (ThrowOnApply)
                throw new InvalidOperationException(
                    "apply failed"
                    );
        }

        public void Restore(WindowModeSpecification mode, WindowBaseline baseline)
        {
            LastRestoredMode = mode.Mode;
        }
    }
}
