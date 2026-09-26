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
    public void NativeInputCallbackProducesNeutralPlatformInputEvent()
    {
        using var threading = new EngineThreadingContext();
        using (threading.EnterRole(ThreadRole.Platform)) { }
        threading.Start();

        PlatformInputEvent? captured = null;
        var boundary = new PlatformInputEventSink(threading, inputEvent =>
        {
            captured = inputEvent;
            return true;
        });

        using (threading.EnterRole(ThreadRole.Platform))
        {
            boundary.OnKeyDown(KeyCode.A);
            Assert.Equal(ThreadRole.Platform, threading.CurrentRole);
        }

        Assert.NotNull(captured);
        Assert.Equal(PlatformInputEventKind.KeyDown, captured.Value.Kind);
        Assert.Equal(KeyCode.A, captured.Value.Key);
        Assert.Equal(ThreadRole.Unknown, threading.CurrentRole);
    }
}
