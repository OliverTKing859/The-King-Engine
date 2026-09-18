using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TKingEngine.API.Module.Window;
using TKingEngine.Composition.Configuration.Diff;
using TKingEngine.Composition.Configuration.Mapping;
using TKingEngine.Composition.Configuration.Runtime;
using TKingEngine.Composition.Configuration.Validation;
using TKingEngine.Infrastructure.Configuration.Discovery;
using TKingEngine.Infrastructure.Configuration.Loading;
using TKingEngine.Infrastructure.Configuration.Models;
using TKingEngine.Infrastructure.Configuration.Parsing;
using TKingEngine.Internal.Graphics.Config;
using TKingEngine.Internal.Window.Config;
using Xunit;

namespace TKingEngine.Test.Infrastructure.Config;

public sealed class SettingsDiffTests : IDisposable
{
    private readonly string projectRoot = Path.Combine(
        Path.GetTempPath(),
        "TKingEngine.SettingsDiff.Tests",
        Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(projectRoot))
            Directory.Delete(projectRoot, recursive: true);
    }

    [Fact]
    public void InitialSnapshotHasNoDiffBaseline()
    {
        var snapshot = RuntimeSettingsSnapshot.CreateInitial(
            CreateState(WindowMode.Windowed, 1920, 1080, true));

        SettingsDiff diff = new RuntimeSettingsDiffCalculator().Calculate(snapshot);

        Assert.False(diff.HasPrevious);
        Assert.False(diff.HasChanges);
        Assert.Empty(diff.Changes);
    }

    [Fact]
    public void ReportsOnlyModeWhenModeChanges()
    {
        var snapshot = RuntimeSettingsSnapshot.CreateInitial(
            CreateState(WindowMode.Windowed, 1920, 1080, true));
        snapshot.Commit(CreateState(WindowMode.BorderlessFullscreen, 1920, 1080, true));

        SettingsDiff diff = new RuntimeSettingsDiffCalculator().Calculate(snapshot);
        SettingsChange change = Assert.Single(diff.Changes);

        Assert.Equal("Window.Mode", change.Path);
        Assert.Equal(WindowMode.Windowed, change.PreviousValue);
        Assert.Equal(WindowMode.BorderlessFullscreen, change.CurrentValue);
    }

    [Fact]
    public void ReportsMultipleIndependentPropertyChanges()
    {
        var snapshot = RuntimeSettingsSnapshot.CreateInitial(
            CreateState(WindowMode.Windowed, 1920, 1080, true));
        snapshot.Commit(CreateState(WindowMode.BorderlessFullscreen, 2560, 1440, false));

        SettingsDiff diff = new RuntimeSettingsDiffCalculator().Calculate(snapshot);
        string[] paths = diff.Changes.Select(change => change.Path).ToArray();

        Assert.Equal(
            new[]
            {
                "Window.Width",
                "Window.Height",
                "Window.Mode",
                "Graphics.VSync"
            },
            paths);
        Assert.DoesNotContain("Window.Resizable", paths);
    }

    [Fact]
    public void EqualTypedStatesProduceNoChanges()
    {
        var snapshot = RuntimeSettingsSnapshot.CreateInitial(
            CreateState(WindowMode.Windowed, 1920, 1080, true));
        snapshot.Commit(CreateState(WindowMode.Windowed, 1920, 1080, true));

        SettingsDiff diff = new RuntimeSettingsDiffCalculator().Calculate(snapshot);

        Assert.True(diff.HasPrevious);
        Assert.False(diff.HasChanges);
        Assert.Empty(diff.Changes);
    }

    [Fact]
    public void ReportsTypedBooleanAndNumericValues()
    {
        var snapshot = RuntimeSettingsSnapshot.CreateInitial(
            CreateState(WindowMode.Windowed, 1920, 1080, true));
        snapshot.Commit(CreateState(WindowMode.Windowed, 2560, 1080, false));

        SettingsDiff diff = new RuntimeSettingsDiffCalculator().Calculate(snapshot);
        SettingsChange width = Assert.Single(
            diff.Changes,
            change => change.Path == "Window.Width");
        SettingsChange vsync = Assert.Single(
            diff.Changes,
            change => change.Path == "Graphics.VSync");

        Assert.IsType<int>(width.PreviousValue);
        Assert.IsType<int>(width.CurrentValue);
        Assert.IsType<bool>(vsync.PreviousValue);
        Assert.IsType<bool>(vsync.CurrentValue);
    }

    [Fact]
    public void FullPipelineProducesSemanticDiffFromValidatedStates()
    {
        SettingsRoot root = new(projectRoot);
        string path = Path.Combine(root.Path, "Engine.toml");
        File.WriteAllText(
            path,
            "[Window]\nMode = \"Windowed\"\nWidth = 1920\nHeight = 1080\n");

        SettingsFile file = Assert.Single(new SettingsFileDiscovery(root).Discover());
        string rawContent = new SettingsLoader().Load(file);
        ConfigurationDocument document = new SettingsParser().Parse(file, rawContent);
        MappedEngineSettings mapped = new EngineSettingsMapper().Map(document);
        SettingsValidationResult validation = new EngineSettingsValidator().Validate(mapped);
        RuntimeSettingsState initial = RuntimeSettingsStateFactory.Create(
            validation.ValidatedSettings!);
        var snapshot = RuntimeSettingsSnapshot.CreateInitial(initial);

        snapshot.Commit(CreateState(WindowMode.BorderlessFullscreen, 1920, 1080, true));

        SettingsDiff diff = new RuntimeSettingsDiffCalculator().Calculate(snapshot);

        Assert.Equal("Window.Mode", Assert.Single(diff.Changes).Path);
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
