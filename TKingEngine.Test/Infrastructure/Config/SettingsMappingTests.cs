using System;
using System.IO;
using TKingEngine.API.Module.Window;
using TKingEngine.Composition.Configuration.Mapping;
using TKingEngine.Infrastructure.Configuration.Discovery;
using TKingEngine.Infrastructure.Configuration.Loading;
using TKingEngine.Infrastructure.Configuration.Models;
using TKingEngine.Infrastructure.Configuration.Parsing;
using Xunit;

namespace TKingEngine.Test.Infrastructure.Config;

public sealed class SettingsMappingTests : IDisposable
{
    private readonly string projectRoot = Path.Combine(
        Path.GetTempPath(),
        "TKingEngine.SettingsMapping.Tests",
        Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(projectRoot))
            Directory.Delete(projectRoot, recursive: true);
    }

    [Fact]
    public void MapsWindowScalarsToExistingTypedWindowConfig()
    {
        MappedEngineSettings settings = Map(
            "[Window]\nWidth = 1920\nHeight = 1080\n");

        Assert.Equal(1920, settings.Window.Width);
        Assert.Equal(1080, settings.Window.Height);
    }

    [Fact]
    public void MapsWindowModeCaseInsensitivelyToTheExistingEnum()
    {
        MappedEngineSettings settings = Map(
            "[Window]\nMode = \"borderlessfullscreen\"\n");

        Assert.Equal(WindowMode.BorderlessFullscreen, settings.Window.Mode);
    }

    [Fact]
    public void MapsExternalBorderlessWindowedNameToExistingMode()
    {
        MappedEngineSettings settings = Map(
            "[Window]\nMode = \"BorderlessWindowed\"\n");

        Assert.Equal(WindowMode.BorderlessWindowed, settings.Window.Mode);
    }

    [Fact]
    public void MapsExternalExclusiveFullscreenNameToExistingMode()
    {
        MappedEngineSettings settings = Map(
            "[Window]\nMode = \"ExclusiveFullscreen\"\n");

        Assert.Equal(WindowMode.ExclusiveFullscreen, settings.Window.Mode);
    }

    [Fact]
    public void MapsGraphicsVSyncToExistingTypedGraphicsConfig()
    {
        MappedEngineSettings settings = Map(
            "[Graphics]\nVSync = false\n");

        Assert.False(settings.Graphics.VSync);
    }

    [Fact]
    public void MissingKnownKeysUseDefaultsOwnedByTypedConfigRecords()
    {
        MappedEngineSettings settings = Map(
            "[Window]\nMode = \"Windowed\"\n");

        Assert.Equal("TKing Engine", settings.Window.Title);
        Assert.Equal(1280, settings.Window.Width);
        Assert.Equal(720, settings.Window.Height);
        Assert.True(settings.Window.Resizable);
        Assert.True(settings.Graphics.VSync);
    }

    [Fact]
    public void WrongTypeProducesATypeMappingError()
    {
        var exception = Assert.Throws<SettingsMappingException>(() => Map(
            "[Window]\nWidth = \"1920\"\n"));

        Assert.Equal("Window", exception.Section);
        Assert.Equal("Width", exception.Key);
        Assert.Equal(typeof(int), exception.ExpectedType);
    }

    [Fact]
    public void UnknownEnumProducesAnEnumMappingError()
    {
        var exception = Assert.Throws<SettingsMappingException>(() => Map(
            "[Window]\nMode = \"Banana\"\n"));

        Assert.Equal("Window", exception.Section);
        Assert.Equal("Mode", exception.Key);
        Assert.Equal(typeof(WindowMode), exception.ExpectedType);
    }

    [Fact]
    public void NegativeIntegerMapsBeforeValidation()
    {
        MappedEngineSettings settings = Map(
            "[Window]\nWidth = -500\n");

        Assert.Equal(-500, settings.Window.Width);
    }

    [Fact]
    public void UnknownKeysAndSectionsAreIgnored()
    {
        MappedEngineSettings settings = Map(
            "[Window]\nMode = \"Windowed\"\nUnknownKey = true\n\n"
            + "[Unknown]\nValue = true\n");

        Assert.Equal(WindowMode.Windowed, settings.Window.Mode);
    }

    [Fact]
    public void DiscoveryLoaderParserAndMapperFormOnePipeline()
    {
        SettingsRoot root = new(projectRoot);
        string path = Path.Combine(root.Path, "User", "Preferences.toml");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(
            path,
            "[Window]\nMode = \"BorderlessFullscreen\"\nWidth = 1920\nHeight = 1080\n");

        SettingsFile file = Assert.Single(new SettingsFileDiscovery(root).Discover());
        string rawContent = new SettingsLoader().Load(file);
        ConfigurationDocument document = new SettingsParser().Parse(file, rawContent);
        MappedEngineSettings settings = new EngineSettingsMapper().Map(document);

        Assert.Equal("User" + Path.DirectorySeparatorChar + "Preferences.toml", file.Identity);
        Assert.Equal(WindowMode.BorderlessFullscreen, settings.Window.Mode);
        Assert.Equal(1920, settings.Window.Width);
        Assert.Equal(1080, settings.Window.Height);
    }

    private MappedEngineSettings Map(string content)
    {
        SettingsRoot root = new(projectRoot);
        string path = Path.Combine(root.Path, "Engine.toml");
        File.WriteAllText(path, content);
        SettingsFile file = new(root, "Engine.toml");
        string rawContent = new SettingsLoader().Load(file);
        ConfigurationDocument document = new SettingsParser().Parse(file, rawContent);

        return new EngineSettingsMapper().Map(document);
    }
}
