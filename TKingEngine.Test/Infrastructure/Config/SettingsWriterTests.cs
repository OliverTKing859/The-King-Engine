using System;
using System.IO;
using TKingEngine.API.Module.Window;
using TKingEngine.Composition.Configuration.Mapping;
using TKingEngine.Composition.Configuration.Persistence;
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

public sealed class SettingsWriterTests : IDisposable
{
    private readonly string projectRoot = Path.Combine(
        Path.GetTempPath(),
        "TKingEngine.SettingsWriter.Tests",
        Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(projectRoot))
            Directory.Delete(projectRoot, recursive: true);
    }

    [Fact]
    public void WritesTypedEngineStateAsToml()
    {
        SettingsRoot root = new(projectRoot);
        RuntimeSettingsState state = CreateState(
            WindowMode.BorderlessFullscreen,
            1920,
            1080,
            false);

        new SettingsWriter().WriteEngineSettings(root.Path, state);

        string content = File.ReadAllText(Path.Combine(root.Path, "Engine.toml"));
        Assert.Contains("[Window]", content);
        Assert.Contains("Mode = \"BorderlessFullscreen\"", content);
        Assert.Contains("Width = 1920", content);
        Assert.Contains("Height = 1080", content);
        Assert.Contains("VSync = false", content);
    }

    [Fact]
    public void WriterRoundTripsThroughExistingParserAndMapper()
    {
        SettingsRoot root = new(projectRoot);
        RuntimeSettingsState expected = CreateState(
            WindowMode.BorderlessFullscreen,
            2560,
            1440,
            false);

        new SettingsWriter().WriteEngineSettings(root.Path, expected);

        SettingsFile file = Assert.Single(new SettingsFileDiscovery(root).Discover());
        string rawContent = new SettingsLoader().Load(file);
        ConfigurationDocument document = new SettingsParser().Parse(file, rawContent);
        MappedEngineSettings mapped = new EngineSettingsMapper().Map(document);
        SettingsValidationResult validation = new EngineSettingsValidator().Validate(mapped);
        RuntimeSettingsState actual = RuntimeSettingsStateFactory.Create(
            validation.ValidatedSettings!);

        Assert.Equal(expected.Window, actual.Window);
        Assert.Equal(expected.Graphics, actual.Graphics);
    }

    [Fact]
    public void WritesWindowedBorderlessUsingExternalBorderlessName()
    {
        SettingsRoot root = new(projectRoot);
        RuntimeSettingsState state = CreateState(
            WindowMode.WindowedBorderless,
            1280,
            720,
            true);

        new SettingsWriter().WriteEngineSettings(root.Path, state);

        string content = File.ReadAllText(Path.Combine(root.Path, "Engine.toml"));
        Assert.Contains("Mode = \"Borderless\"", content);
    }

    [Fact]
    public void WritesExclusiveFullscreenUsingExternalName()
    {
        SettingsRoot root = new(projectRoot);
        RuntimeSettingsState state = CreateState(
            WindowMode.FullscreenExclusive,
            1280,
            720,
            true);

        new SettingsWriter().WriteEngineSettings(root.Path, state);

        string content = File.ReadAllText(Path.Combine(root.Path, "Engine.toml"));
        Assert.Contains("Mode = \"ExclusiveFullscreen\"", content);
    }

    [Fact]
    public void WriterCreatesMissingSettingsDirectoryAndFile()
    {
        string settingsRootPath = Path.Combine(projectRoot, "Nested", "Settings");
        RuntimeSettingsState state = CreateState(
            WindowMode.Windowed,
            1280,
            720,
            true);

        new SettingsWriter().WriteEngineSettings(settingsRootPath, state);

        Assert.True(File.Exists(Path.Combine(settingsRootPath, "Engine.toml")));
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
