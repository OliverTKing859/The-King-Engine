using TKingEngine.API.Module.Window;
using TKingEngine.Composition.Configuration.Diff;
using TKingEngine.Composition.Configuration.Mapping;
using TKingEngine.Composition.Configuration.Runtime;
using TKingEngine.Composition.Configuration.Validation;
using TKingEngine.Internal.Graphics.Config;
using TKingEngine.Internal.Window.Config;
using TKingEngine.Root.Engine.Composition.Reload;
using Xunit;

namespace TKingEngine.Test.Infrastructure.Config;

public sealed class SettingsApplyRoutingTests
{
    [Fact]
    public void UnchangedDiffProducesNoChange()
    {
        RuntimeSettingsState current = CreateState(WindowMode.Windowed, 1920, 1080, true);
        SettingsDiff diff = new RuntimeSettingsDiffCalculator().Calculate(current, current);

        SettingsApplyResult result = new RuntimeSettingsApplyRouter(null).Apply(current, diff);

        Assert.Equal(SettingsApplyStatus.NoChange, result.Status);
    }

    [Fact]
    public void GraphicsVSyncIsReportedAsRestartRequiredWhenNoRuntimeOwnerExists()
    {
        RuntimeSettingsState previous = CreateState(WindowMode.Windowed, 1920, 1080, true);
        RuntimeSettingsState candidate = CreateState(WindowMode.Windowed, 1920, 1080, false);
        SettingsDiff diff = new RuntimeSettingsDiffCalculator().Calculate(previous, candidate);

        SettingsApplyResult result = new RuntimeSettingsApplyRouter(null).Apply(candidate, diff);

        Assert.Equal(SettingsApplyStatus.RestartRequired, result.Status);
    }

    [Fact]
    public void WindowChangeWithoutWindowOwnerFailsExplicitly()
    {
        RuntimeSettingsState previous = CreateState(WindowMode.Windowed, 1920, 1080, true);
        RuntimeSettingsState candidate = CreateState(
            WindowMode.BorderlessFullscreen,
            1920,
            1080,
            true);
        SettingsDiff diff = new RuntimeSettingsDiffCalculator().Calculate(previous, candidate);

        SettingsApplyResult result = new RuntimeSettingsApplyRouter(null).Apply(candidate, diff);

        Assert.Equal(SettingsApplyStatus.Failed, result.Status);
    }

    private static RuntimeSettingsState CreateState(
        WindowMode mode,
        int width,
        int height,
        bool vsync)
    {
        var mapped = new MappedEngineSettings(
            new WindowConfig
            {
                Mode = mode,
                Width = width,
                Height = height
            },
            new GraphicsConfig { VSync = vsync });

        return RuntimeSettingsStateFactory.Create(
            new ValidatedEngineSettings(mapped));
    }
}
