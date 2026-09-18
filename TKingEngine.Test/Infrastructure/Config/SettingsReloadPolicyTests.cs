using TKingEngine.API.Module.Window;
using TKingEngine.Composition.Configuration.Diff;
using TKingEngine.Composition.Configuration.Policy;
using Xunit;

namespace TKingEngine.Test.Infrastructure.Config;

public sealed class SettingsReloadPolicyTests
{
    private readonly SettingsReloadPolicyResolver resolver = new();

    [Fact]
    public void WindowModeIsHotReloadable()
    {
        var change = new SettingsChange(
            "Window.Mode",
            WindowMode.Windowed,
            WindowMode.BorderlessFullscreen);

        Assert.Equal(SettingsReloadPolicy.HotReload, resolver.Resolve(change));
    }

    [Fact]
    public void WindowDimensionsAreHotReloadable()
    {
        Assert.Equal(
            SettingsReloadPolicy.HotReload,
            resolver.Resolve(new SettingsChange("Window.Width", 1920, 2560)));
        Assert.Equal(
            SettingsReloadPolicy.HotReload,
            resolver.Resolve(new SettingsChange("Window.Height", 1080, 1440)));
    }

    [Fact]
    public void GraphicsVSyncRequiresRestartWithCurrentRuntimeCapabilities()
    {
        var change = new SettingsChange("Graphics.VSync", true, false);

        Assert.Equal(SettingsReloadPolicy.RequiresRestart, resolver.Resolve(change));
    }

    [Fact]
    public void UnknownPathsUseConservativeRestartPolicy()
    {
        var change = new SettingsChange("Graphics.FutureSetting", 1, 2);

        Assert.Equal(SettingsReloadPolicy.RequiresRestart, resolver.Resolve(change));
    }
}
