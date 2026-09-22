using System;
using TKingEngine.API.Module.Window;
using TKingEngine.Mathematics.Albredo.Vector2;
using TKingEngine.Modules.Window.Mode.Registry;
using TKingEngine.Modules.Window.Mode.Specification;
using TKingEngine.Modules.Window.State;
using TKingEngine.Modules.Window.Transition;
using Xunit;

namespace TKingEngine.Test.Modules.Window;

public sealed class WindowRuntimeApplyTests
{
    [Fact]
    public void SameWindowModeIsANoOp()
    {
        var state = new WindowRuntimeState(
            new Vec2I<int>(1280, 720),
            WindowMode.Windowed);
        var driver = new RecordingDriver();
        var transition = new WindowTransition(
            state,
            new WindowBaseline(state.Size),
            WindowModeRegistry.Shared,
            driver);

        Assert.False(transition.Execute(WindowMode.Windowed));
        Assert.Equal(0, driver.ApplyCount);
        Assert.Equal(WindowMode.Windowed, state.Mode);
    }

    [Fact]
    public void ModeChangeIsAppliedByTheWindowOwner()
    {
        var state = new WindowRuntimeState(
            new Vec2I<int>(1280, 720),
            WindowMode.Windowed);
        var driver = new RecordingDriver();
        var transition = new WindowTransition(
            state,
            new WindowBaseline(state.Size),
            WindowModeRegistry.Shared,
            driver);

        Assert.True(transition.Execute(WindowMode.BorderlessWindowed));
        Assert.Equal(1, driver.ApplyCount);
        Assert.Equal(WindowMode.BorderlessWindowed, state.Mode);
    }

    private sealed class RecordingDriver : IWindowTransitionDriver
    {
        public int ApplyCount { get; private set; }

        public void Reset(WindowModeSpecification current)
        {
        }

        public void RestoreBaseline(WindowBaseline baseline)
        {
        }

        public void Apply(WindowModeSpecification target, WindowBaseline baseline)
            => ApplyCount++;

        public void Restore(WindowModeSpecification mode, WindowBaseline baseline)
        {
        }
    }
}
