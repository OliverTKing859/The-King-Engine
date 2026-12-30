using Xunit;

using TKingEngine.API.Core.Game;
using TKingEngine.API.Module.Config;
using TKingEngine.API.Module.Window;

using TKingEngine.Internal.Window.Config;

using TKingEngine.Infrastructure.Logger.Console;

using TKingEngine.Modules.Window.Config;

namespace TKingEngine.Tests.Modules.Window;

public sealed class WindowConfigurationServiceTests
{
    [Fact]
    public void SuccessfulRuntimeApplyCommitsDesiredStateAndPersists()
    {
        bool persisted = false;
        var service = CreateService(
            _ => true,
            (_, _) => persisted = true
            );

        RuntimeSettingsChangeResult result = service.ApplyRuntimeSettings(
            new WindowSettingsChange { Mode = WindowMode.Fullscreen }
            );

        Assert.Equal(RuntimeSettingsChangeStatus.Applied, result.Status);
        Assert.Equal(WindowMode.Fullscreen, service.State.Mode);
        Assert.True(persisted);
    }

    [Fact]
    public void FailedRuntimeApplyDoesNotCommitOrPersist()
    {
        bool persisted = false;
        var service = CreateService(
            _ => throw new InvalidOperationException(
                "apply failed"
                ),
            (_, _) => persisted = true
            );

        RuntimeSettingsChangeResult result = service.ApplyRuntimeSettings(
            new WindowSettingsChange { Mode = WindowMode.Fullscreen }
            );

        Assert.Equal(RuntimeSettingsChangeStatus.Failed, result.Status);
        Assert.Equal(WindowMode.Windowed, service.State.Mode);
        Assert.False(persisted);
    }

    [Fact]
    public void PersistenceFailureDoesNotUndoSuccessfulRuntimeApply()
    {
        var service = CreateService(
            _ => true,
            (_, _) => throw new IOException(
                "write failed"
                )
            );

        RuntimeSettingsChangeResult result = service.ApplyRuntimeSettings(
            new WindowSettingsChange { Mode = WindowMode.Fullscreen }
            );

        Assert.Equal(RuntimeSettingsChangeStatus.PersistenceFailed, result.Status);
        Assert.Equal(WindowMode.Fullscreen, service.State.Mode);
    }

    [Theory]
    [InlineData("Windowed", WindowMode.Windowed)]
    [InlineData("Fullscreen", WindowMode.Fullscreen)]
    public void StartupConfigurationPreparesAndAppliesConfiguredWindowMode(
        string     modeName,
        WindowMode expectedMode
        )
    {
        WindowMode? appliedMode = null;
        var service = new WindowConfigurationService(
            new ConsoleLogger(),
            () => new TestConfiguration(modeName),
            new EngineWindowConfig()
            );

        service.Prepare();
        service.BindTransition(mode =>
        {
            appliedMode = mode;

            return mode != WindowMode.Fullscreen || expectedMode == WindowMode.Fullscreen;
        }
        );

        service.Activate();

        Assert.Equal(expectedMode, service.State.Mode);
        Assert.Equal(expectedMode, appliedMode);
    }

    private static WindowConfigurationService CreateService(
        Func<WindowMode, bool>                               apply,
        Action<string, IReadOnlyDictionary<string, object?>> persist
        )
    {
        var service = new WindowConfigurationService(
            new ConsoleLogger(),
            () => new EmptyConfiguration(),
            new EngineWindowConfig(),
            persist
            );
        service.BindTransition(apply);
        service.Prepare();

        return service;
    }

    private sealed class EmptyConfiguration : IConfig
    {
        public bool TryGet<TConfig>(out TConfig? configuration)
            where TConfig : class
        {
            configuration = null;

            return false;
        }
    }

    private sealed class TestConfiguration : IConfig
    {
        private readonly IGameConfiguration _gameConfiguration;

        public TestConfiguration(string mode)
            => _gameConfiguration = new GameConfiguration(mode);

        public bool TryGet<TConfig>(out TConfig? configuration)
            where TConfig : class
        {
            configuration = _gameConfiguration as TConfig;

            return configuration is not null;
        }
    }

    private sealed class GameConfiguration : IGameConfiguration
    {
        private readonly string _mode;

        public IReadOnlyDictionary<string, object?> Values
            => new Dictionary<string, object?>();

        public GameConfiguration(string mode)
            => this._mode = mode;

        public bool TryGet<T>(
            string section,
            string key,
            out T  value
            )
        {
            if (section == "Window" && key == "Mode" && typeof(T) == typeof(string))
            {
                value = (T)(object)_mode;

                return true;
            }

            value = default!;

            return false;
        }
    }
}
