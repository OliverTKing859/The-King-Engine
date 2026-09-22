using System;
using System.IO;
using TKingEngine.Composition.Configuration.Registry;
using TKingEngine.Infrastructure.Text.Configuration;
using Xunit;

namespace TKingEngine.Test.Infrastructure.Config;

public sealed class ConfigurationSourceRegistryTests : IDisposable
{
    private readonly string projectRoot = Path.Combine(
        Path.GetTempPath(),
        "TKingEngine.ConfigurationSources.Tests",
        Guid.NewGuid().ToString("N"));

    [Fact]
    public void LoadsEngineAndGameConfigThroughOneTomlPipelineAndMergesGameOverrides()
    {
        string configPath = Path.Combine(projectRoot, "Options", "config");
        Directory.CreateDirectory(configPath);
        File.WriteAllText(
            Path.Combine(configPath, "Engine.toml"),
            "[Window]\nWidth = 1920\nHeight = 1080\nTitle = \"Engine\"\n"
            + "[Graphics.Rendering]\nVSync = true\n");
        File.WriteAllText(
            Path.Combine(configPath, "Game.toml"),
            "[Window]\nTitle = \"Game\"\n"
            + "[Graphics.Rendering]\nMSAA = 4\n");

        ConfigurationDocument document =
            ConfigurationSourceRegistry.Register(projectRoot)
                .LoadEffectiveConfiguration()!;
        var window = Assert.IsType<ConfigurationTable>(document.Root.Values["Window"]);
        var rendering = Assert.IsType<ConfigurationTable>(
            Assert.IsType<ConfigurationTable>(document.Root.Values["Graphics"])
                .Values["Rendering"]);

        Assert.Equal("Game", Scalar(window, "Title"));
        Assert.Equal(1920L, Scalar(window, "Width"));
        Assert.Equal(1080L, Scalar(window, "Height"));
        Assert.Equal(true, Scalar(rendering, "VSync"));
        Assert.Equal(4L, Scalar(rendering, "MSAA"));
    }

    public void Dispose()
    {
        if (Directory.Exists(projectRoot))
            Directory.Delete(projectRoot, recursive: true);
    }

    private static object? Scalar(ConfigurationTable table, string key)
        => Assert.IsType<ConfigurationScalar>(table.Values[key]).Value;
}
