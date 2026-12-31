using Xunit;

using TKingEngine.API.Module.Window;

using TKingEngine.Modules.Window.Config.State;
using TKingEngine.Modules.Window.State;

namespace TKingEngine.Tests.Modules.Window;

public sealed class WindowConfigStateTests
{
    [Fact]
    public void DesiredWindowConfigurationIsSeparateFromRuntimeState()
    {
        var configuration = new WindowConfigState();
        var runtime = new WindowRuntimeState(
            new TKingEngine.Mathematics.Albredo.Vector2.Vec2I<int>(1280, 720),
            WindowMode.Windowed
            );

        configuration.Set(
            "Game",
            1920,
            1080,
            true,
            WindowMode.Fullscreen
            );

        Assert.Equal(WindowMode.Fullscreen, configuration.Mode);
        Assert.Equal(WindowMode.Windowed, runtime.Mode);
        Assert.Equal(1920, configuration.Width);
        Assert.Equal(1280, runtime.Size.X);
    }
}
