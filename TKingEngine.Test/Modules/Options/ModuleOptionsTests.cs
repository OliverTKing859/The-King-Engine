using TKingEngine.API.Module.Window;
using TKingEngine.Modules.Graphics.Options;
using TKingEngine.Modules.Graphics.Config;
using TKingEngine.Modules.Input.Config;
using TKingEngine.Modules.Input.Options;
using TKingEngine.Modules.Window.Config;
using TKingEngine.Modules.Window.Options;
using ModuleWindowConfig = TKingEngine.Modules.Window.Options.WindowConfig;
using Xunit;

namespace TKingEngine.Test.Modules.Options;

public sealed class ModuleOptionsTests
{
    [Fact]
    public void WindowOptionsSeparateInitialTitleFromRuntimeValues()
    {
        var config = new ModuleWindowConfig();
        var settings = new WindowSettings();

        Assert.Equal("Game", config.Title);
        Assert.Equal(1280, settings.Width);
        Assert.Equal(720, settings.Height);
        Assert.Equal(WindowMode.Windowed, settings.Mode);
        Assert.True(settings.Resizable);
    }

    [Fact]
    public void InputConfigOwnsPhysicalDeviceStartupFlags()
    {
        var config = new InputConfig();

        Assert.True(config.EnableKeyboard);
        Assert.True(config.EnableMouse);
        Assert.False(config.EnableGamepad);
    }

    [Fact]
    public void GraphicsOptionsSeparateBackendConfigFromVSyncSettings()
    {
        var config = new GraphicsConfig();
        var settings = new GraphicsSettings();

        Assert.Equal("Vulkan", config.Backend);
        Assert.True(settings.VSync);
    }

    [Fact]
    public void WindowPolicyKeepsModeRuntimeConfigurableAndStructuralValuesOutOfRuntimeApply()
    {
        Assert.Equal(
            WindowSettingPolicy.RuntimeConfigurable,
            WindowConfigurationPolicy.Get(WindowSetting.Mode));
        Assert.Equal(
            WindowSettingPolicy.StartupOnly,
            WindowConfigurationPolicy.Get(WindowSetting.Width));
        Assert.Equal(
            WindowSettingPolicy.RestartRequired,
            WindowConfigurationPolicy.Get(WindowSetting.Backend));
    }

    [Fact]
    public void GraphicsAndInputPoliciesBelongToTheirModules()
    {
        Assert.Equal(
            GraphicsSettingPolicy.RestartRequired,
            GraphicsConfigurationPolicy.Get(GraphicsSetting.VSync));
        Assert.Equal(
            InputSettingPolicy.StartupOnly,
            InputConfigurationPolicy.Get(InputSetting.EnableMouse));
    }
}
