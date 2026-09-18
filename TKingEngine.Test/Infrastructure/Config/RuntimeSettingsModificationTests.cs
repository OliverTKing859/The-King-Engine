using TKingEngine.API.Core.Game;
using TKingEngine.API.Module.Window;
using TKingEngine.Composition.Configuration.Mapping;
using TKingEngine.Composition.Configuration.Persistence;
using TKingEngine.Composition.Configuration.Runtime;
using TKingEngine.Composition.Configuration.Validation;
using TKingEngine.Root.Engine.Composition.Reload;
using TKingEngine.Internal.Graphics.Config;
using TKingEngine.Internal.Window.Config;
using Xunit;

namespace TKingEngine.Test.Infrastructure.Config;

public sealed class RuntimeSettingsModificationTests
{
    [Fact]
    public void InvalidRuntimeChangeDoesNotModifySnapshot()
    {
        RuntimeSettingsState current = CreateState(1920, 1080, WindowMode.Windowed);
        var snapshot = RuntimeSettingsSnapshot.CreateInitial(current);
        var facade = new RuntimeSettingsFacade(snapshot, null, null);

        RuntimeSettingsChangeResult result = facade.UpdateWindow(
            new WindowSettingsChange { Width = -500 });

        Assert.Equal(RuntimeSettingsChangeStatus.Invalid, result.Status);
        Assert.Null(snapshot.Previous);
        Assert.Same(current, snapshot.Current);
    }

    [Fact]
    public void UnchangedRuntimeChangeDoesNotApply()
    {
        RuntimeSettingsState current = CreateState(1920, 1080, WindowMode.Windowed);
        var snapshot = RuntimeSettingsSnapshot.CreateInitial(current);
        var facade = new RuntimeSettingsFacade(snapshot, null, null);

        RuntimeSettingsChangeResult result = facade.UpdateWindow(
            new WindowSettingsChange { Mode = WindowMode.Windowed });

        Assert.Equal(RuntimeSettingsChangeStatus.NoChange, result.Status);
        Assert.Null(snapshot.Previous);
    }

    [Fact]
    public void ApplyFailureDoesNotCommitRuntimeCandidate()
    {
        RuntimeSettingsState current = CreateState(1920, 1080, WindowMode.Windowed);
        var snapshot = RuntimeSettingsSnapshot.CreateInitial(current);
        var facade = new RuntimeSettingsFacade(snapshot, null, null);

        RuntimeSettingsChangeResult result = facade.UpdateWindow(
            new WindowSettingsChange
            {
                Mode = WindowMode.BorderlessFullscreen,
                Width = 2560,
                Height = 1440
            });

        Assert.Equal(RuntimeSettingsChangeStatus.Failed, result.Status);
        Assert.Null(snapshot.Previous);
        Assert.Same(current, snapshot.Current);
    }

    [Fact]
    public void AcceptedExternalStateIsMarkedCleanAndPersisted()
    {
        RuntimeSettingsState current = CreateState(1920, 1080, WindowMode.Windowed);
        RuntimeSettingsState accepted = CreateState(
            1920,
            1080,
            WindowMode.BorderlessFullscreen);
        var facade = new RuntimeSettingsFacade(
            RuntimeSettingsSnapshot.CreateInitial(current),
            null,
            null);

        facade.MarkExternallyPersisted(accepted);

        Assert.Equal(RuntimePersistenceState.Clean, facade.PersistenceState);
        Assert.Same(accepted, facade.PersistedState);
    }

    private static RuntimeSettingsState CreateState(
        int width,
        int height,
        WindowMode mode)
    {
        var mapped = new MappedEngineSettings(
            new WindowConfig
            {
                Width = width,
                Height = height,
                Mode = mode
            },
            new GraphicsConfig());

        return RuntimeSettingsStateFactory.Create(
            new ValidatedEngineSettings(mapped));
    }
}
