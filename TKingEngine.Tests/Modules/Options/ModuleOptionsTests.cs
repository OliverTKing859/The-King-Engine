using TKingEngine.API.Module.Window;
using TKingEngine.Modules.Graphics.Options;
using TKingEngine.Modules.Input.Config;
using TKingEngine.Modules.Input.Options;
using TKingEngine.Modules.Graphics.Config;
using TKingEngine.Modules.Window.Config;
using TKingEngine.Modules.Window.Options;
using ModuleWindowConfig = TKingEngine.Modules.Window.Options.WindowConfig;
using Xunit;

namespace TKingEngine.Tests.Modules.Options;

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
            GraphicsSettingPolicy.RuntimeConfigurable,
            GraphicsConfigurationPolicy.Get(GraphicsSetting.VSync));
        Assert.Equal(
            InputSettingPolicy.StartupOnly,
            InputConfigurationPolicy.Get(InputSetting.EnableMouse));
    }

    [Fact]
    public void InputConfigurationServiceOwnsDesiredStateSeparatelyFromInputRuntimeState()
    {
        var service = new InputConfigurationService(
            () => new EmptyConfiguration(),
            new TKingEngine.Internal.Input.Backend.Config.InputConfig());

        service.Prepare();

        Assert.True(service.State.EnableKeyboard);
        Assert.True(service.State.EnableMouse);
        Assert.False(service.State.EnableGamepad);
    }

    [Fact]
    public void GraphicsConfigurationServiceOwnsDesiredVSyncState()
    {
        var service = new GraphicsConfigurationService(
            () => new EmptyConfiguration(),
            new TKingEngine.Internal.Graphics.Config.GraphicsConfig());

        service.Prepare();

        Assert.True(service.State.VSync);
    }

    [Fact]
    public void GraphicsConfigurationIsPreparedFromStartupData()
    {
        var service = new GraphicsConfigurationService(
            () => new TestConfiguration(new Dictionary<(string Section, string Key), object?>
            {
                [("Graphics", "VSync")] = false
            }),
            new TKingEngine.Internal.Graphics.Config.GraphicsConfig());

        service.Prepare();

        Assert.False(service.State.VSync);
    }

    [Fact]
    public void InputConfigurationIsPreparedFromStartupData()
    {
        var service = new InputConfigurationService(
            () => new TestConfiguration(new Dictionary<(string Section, string Key), object?>
            {
                [("Input", "EnableKeyboard")] = true,
                [("Input", "EnableMouse")] = false,
                [("Input", "EnableGamepad")] = true
            }),
            new TKingEngine.Internal.Input.Backend.Config.InputConfig());

        service.Prepare();

        Assert.True(service.State.EnableKeyboard);
        Assert.False(service.State.EnableMouse);
        Assert.True(service.State.EnableGamepad);
    }

    private sealed class EmptyConfiguration : TKingEngine.API.Module.Config.IConfig
    {
        public bool TryGet<TConfig>(out TConfig? configuration)
            where TConfig : class
        {
            configuration = null;
            return false;
        }
    }

    private sealed class TestConfiguration : TKingEngine.API.Module.Config.IConfig
    {
        private readonly IReadOnlyDictionary<(string Section, string Key), object?> _values;
        private readonly TKingEngine.API.Core.Game.IGameConfiguration _gameConfiguration;

        public TestConfiguration(
            IReadOnlyDictionary<(string Section, string Key), object?> values)
        {
            this._values = values;
            _gameConfiguration = new GameConfiguration(values);
        }

        public bool TryGet<TConfig>(out TConfig? configuration)
            where TConfig : class
        {
            configuration = _gameConfiguration as TConfig;
            return configuration is not null;
        }

        private sealed class GameConfiguration : TKingEngine.API.Core.Game.IGameConfiguration
        {
            private readonly IReadOnlyDictionary<(string Section, string Key), object?> _values;

            public GameConfiguration(
                IReadOnlyDictionary<(string Section, string Key), object?> values)
                => this._values = values;

            public IReadOnlyDictionary<string, object?> Values
                => new Dictionary<string, object?>();

            public bool TryGet<T>(string section, string key, out T value)
            {
                if (_values.TryGetValue((section, key), out object? raw)
                    && raw is T typed)
                {
                    value = typed;
                    return true;
                }

                value = default!;
                return false;
            }
        }
    }
}
