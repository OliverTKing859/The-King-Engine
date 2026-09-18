using System;
using System.IO;
using TKingEngine.API.Module.Window;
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

public sealed class SettingsRuntimeStateTests : IDisposable
{
    private readonly string projectRoot = Path.Combine(
        Path.GetTempPath(),
        "TKingEngine.SettingsRuntimeState.Tests",
        Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(projectRoot))
            Directory.Delete(projectRoot, recursive: true);
    }

    [Fact]
    public void CreatesRuntimeStateOnlyFromValidatedSettings()
    {
        var mapped = new MappedEngineSettings(
            new WindowConfig
            {
                Mode = WindowMode.BorderlessFullscreen,
                Width = 1920,
                Height = 1080
            },
            new GraphicsConfig { VSync = false });
        var validated = new ValidatedEngineSettings(mapped);

        RuntimeSettingsState state = RuntimeSettingsStateFactory.Create(validated);

        Assert.Equal(WindowMode.BorderlessFullscreen, state.Window.Mode);
        Assert.Equal(1920, state.Window.Width);
        Assert.Equal(1080, state.Window.Height);
        Assert.False(state.Graphics.VSync);
    }

    [Fact]
    public void InvalidValidationResultCannotProduceRuntimeState()
    {
        var invalid = SettingsValidationResult.Invalid(
            new[]
            {
                new SettingsValidationError(
                    "Engine.toml",
                    "Window",
                    "Width",
                    -500,
                    "Width > 0",
                    "Window width must be greater than zero.")
            });

        Assert.False(invalid.IsValid);
        Assert.Null(invalid.ValidatedSettings);
    }

    [Fact]
    public void InvalidCandidateLeavesExistingStateUntouched()
    {
        var current = RuntimeSettingsStateFactory.Create(
            new ValidatedEngineSettings(
                new MappedEngineSettings(
                    new WindowConfig { Width = 1280, Height = 720 },
                    new GraphicsConfig())));
        var invalidCandidate = SettingsValidationResult.Invalid(
            new[]
            {
                new SettingsValidationError(
                    null,
                    "Window",
                    "Height",
                    0,
                    "Height > 0",
                    "Window height must be greater than zero.")
            });

        RuntimeSettingsState afterValidation = invalidCandidate.IsValid
            ? RuntimeSettingsStateFactory.Create(invalidCandidate.ValidatedSettings!)
            : current;

        Assert.Same(current, afterValidation);
        Assert.Equal(1280, afterValidation.Window.Width);
        Assert.Equal(720, afterValidation.Window.Height);
    }

    [Fact]
    public void FullPipelineProducesRuntimeStateFromValidatedFileData()
    {
        SettingsRoot root = new(projectRoot);
        string path = Path.Combine(root.Path, "Engine.toml");
        File.WriteAllText(
            path,
            "[Window]\nMode = \"BorderlessFullscreen\"\n"
            + "Width = 1920\nHeight = 1080\n\n"
            + "[Graphics]\nVSync = false\n");

        SettingsFile file = Assert.Single(new SettingsFileDiscovery(root).Discover());
        string rawContent = new SettingsLoader().Load(file);
        ConfigurationDocument document = new SettingsParser().Parse(file, rawContent);
        MappedEngineSettings mapped = new EngineSettingsMapper().Map(document);
        SettingsValidationResult validation = new EngineSettingsValidator().Validate(
            mapped,
            file.RelativePath);
        RuntimeSettingsState state = RuntimeSettingsStateFactory.Create(
            validation.ValidatedSettings!);

        Assert.Equal(WindowMode.BorderlessFullscreen, state.Window.Mode);
        Assert.Equal(1920, state.Window.Width);
        Assert.Equal(1080, state.Window.Height);
        Assert.False(state.Graphics.VSync);
    }
}
