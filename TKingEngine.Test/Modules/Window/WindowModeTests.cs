using TKingEngine.API.Module.Window;
using Xunit;

namespace TKingEngine.Test.Modules.Window;

public sealed class WindowModeTests
{
    [Fact]
    public void DefinesTheFiveIndependentModes()
    {
        WindowMode[] modes = Enum.GetValues<WindowMode>();

        Assert.Equal(5, modes.Length);
        Assert.Contains(WindowMode.Windowed, modes);
        Assert.Contains(WindowMode.BorderlessWindowed, modes);
        Assert.Contains(WindowMode.BorderlessFullscreen, modes);
        Assert.Contains(WindowMode.Fullscreen, modes);
        Assert.Contains(WindowMode.ExclusiveFullscreen, modes);
    }

    [Fact]
    public void BorderlessFullscreenIsNotAnAliasForFullscreen()
    {
        Assert.NotEqual(WindowMode.BorderlessFullscreen, WindowMode.Fullscreen);
        Assert.NotEqual(WindowMode.BorderlessWindowed, WindowMode.BorderlessFullscreen);
        Assert.NotEqual(WindowMode.Fullscreen, WindowMode.ExclusiveFullscreen);
    }

    [Fact]
    public void UsesTheCurrentBorderlessFullscreenName()
    {
        string[] names = Enum.GetNames<WindowMode>();

        Assert.Contains("BorderlessFullscreen", names);
        Assert.DoesNotContain("Borderless", names);
    }
}
