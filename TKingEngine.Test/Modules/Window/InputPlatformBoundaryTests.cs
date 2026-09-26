using TKingEngine.API.Module.Input.Mapping.Axis;
using TKingEngine.API.Module.Input.Mapping.Gamepad;
using TKingEngine.API.Module.Input.Mapping.Keyboard;
using TKingEngine.API.Module.Input.Mapping.Mouse;
using TKingEngine.Core.Threading;
using TKingEngine.Internal.Core.Threading;
using TKingEngine.Internal.Input.Sink;
using TKingEngine.Mathematics.Albredo.Vector2;
using TKingEngine.Modules.Input.Device;
using Xunit;

namespace TKingEngine.Test.Modules.Window;

public sealed class InputPlatformBoundaryTests
{
    [Fact]
    public void NativeInputCallbackEntersGameOwnershipScope()
    {
        using var threading = new EngineThreadingContext();
        using (threading.EnterRole(ThreadRole.Platform)) { }
        threading.Start();

        var sink = new RecordingInputSink(threading);
        var boundary = new GameOwnedInputSink(threading, sink);

        using (threading.EnterRole(ThreadRole.Platform))
        {
            boundary.OnKeyDown(default);
            Assert.Equal(ThreadRole.Platform, threading.CurrentRole);
        }

        Assert.Equal(ThreadRole.Game, sink.RoleDuringCallback);
        Assert.Equal(ThreadRole.Unknown, threading.CurrentRole);
    }

    private sealed class RecordingInputSink(IEngineThreadingContext threading) : IInputSink
    {
        public ThreadRole RoleDuringCallback { get; private set; }

        public void OnKeyDown(KeyCode key) => CaptureRole();

        public void OnKeyUp(KeyCode key) => CaptureRole();

        public void OnMouseMove(Vec2F<double> position, Vec2F<double> delta) => CaptureRole();

        public void OnMouseButtonDown(MouseButton button) => CaptureRole();

        public void OnMouseButtonUp(MouseButton button) => CaptureRole();

        public void OnScroll(Vec2F<double> delta) => CaptureRole();

        public void OnGamepadButtonDown(GamepadButton button) => CaptureRole();

        public void OnGamepadButtonUp(GamepadButton button) => CaptureRole();

        public void OnGamepadAxis(GamepadAxis axis, double value) => CaptureRole();

        private void CaptureRole() => RoleDuringCallback = threading.CurrentRole;
    }
}
