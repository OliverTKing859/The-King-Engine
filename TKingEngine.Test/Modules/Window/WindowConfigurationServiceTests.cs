using TKingEngine.API.Core.Game;
using TKingEngine.API.Module.Config;
using TKingEngine.API.Module.Window;
using TKingEngine.Infrastructure.Logger.Console;
using TKingEngine.Internal.Window.Config;
using TKingEngine.Modules.Window.Config;
using EngineWindowConfig = TKingEngine.Internal.Window.Config.WindowConfig;
using Xunit;

namespace TKingEngine.Test.Modules.Window;

public sealed class WindowConfigurationServiceTests
{
    [Fact]
    public void SuccessfulRuntimeApplyCommitsDesiredStateAndPersists()
    {
        bool persisted = false;
        var service = CreateService(
            _ => true,
            (_, _) => persisted = true);

        RuntimeSettingsChangeResult result = service.ApplyRuntimeSettings(
            new WindowSettingsChange { Mode = WindowMode.Fullscreen });

        Assert.Equal(RuntimeSettingsChangeStatus.Applied, result.Status);
        Assert.Equal(WindowMode.Fullscreen, service.State.Mode);
        Assert.True(persisted);
    }

    [Fact]
    public void FailedRuntimeApplyDoesNotCommitOrPersist()
    {
        bool persisted = false;
        var service = CreateService(
            _ => throw new InvalidOperationException("apply failed"),
            (_, _) => persisted = true);

        RuntimeSettingsChangeResult result = service.ApplyRuntimeSettings(
            new WindowSettingsChange { Mode = WindowMode.Fullscreen });

        Assert.Equal(RuntimeSettingsChangeStatus.Failed, result.Status);
        Assert.Equal(WindowMode.Windowed, service.State.Mode);
        Assert.False(persisted);
    }

    [Fact]
    public void PersistenceFailureDoesNotUndoSuccessfulRuntimeApply()
    {
        var service = CreateService(
            _ => true,
            (_, _) => throw new IOException("write failed"));

        RuntimeSettingsChangeResult result = service.ApplyRuntimeSettings(
            new WindowSettingsChange { Mode = WindowMode.Fullscreen });

        Assert.Equal(RuntimeSettingsChangeStatus.PersistenceFailed, result.Status);
        Assert.Equal(WindowMode.Fullscreen, service.State.Mode);
    }

    private static WindowConfigurationService CreateService(
        Func<WindowMode, bool> apply,
        Action<string, IReadOnlyDictionary<string, object?>> persist)
    {
        var service = new WindowConfigurationService(
            new ConsoleLogger(),
            () => new EmptyConfiguration(),
            new EngineWindowConfig(),
            persist);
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
}
