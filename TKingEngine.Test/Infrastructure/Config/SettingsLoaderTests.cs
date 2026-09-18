using System;
using System.IO;
using System.Text;
using TKingEngine.Infrastructure.Configuration.Discovery;
using TKingEngine.Infrastructure.Configuration.Loading;
using Xunit;

namespace TKingEngine.Test.Infrastructure.Config;

public sealed class SettingsLoaderTests : IDisposable
{
    private readonly string projectRoot = Path.Combine(
        Path.GetTempPath(),
        "TKingEngine.SettingsLoader.Tests",
        Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(projectRoot))
            Directory.Delete(projectRoot, recursive: true);
    }

    [Fact]
    public void Load_ExistingFile_ReturnsUtf8Content()
    {
        SettingsRoot root = new(projectRoot);
        string path = Path.Combine(root.Path, "Engine.toml");
        File.WriteAllText(path, "Name = \"CyA\"", Encoding.UTF8);
        SettingsFile file = new(root, "Engine.toml");

        string content = new SettingsLoader().Load(file);

        Assert.Equal("Name = \"CyA\"", content);
        Assert.Equal(SettingsFileState.Loaded, file.State);
    }

    [Fact]
    public void Load_EmptyFile_ReturnsEmptyContent()
    {
        SettingsRoot root = new(projectRoot);
        string path = Path.Combine(root.Path, "Empty.toml");
        File.WriteAllText(path, string.Empty);
        SettingsFile file = new(root, "Empty.toml");

        Assert.Empty(new SettingsLoader().Load(file));
    }

    [Fact]
    public void Load_MissingFile_ReturnsLoadingErrorAndMarksRemoved()
    {
        SettingsRoot root = new(projectRoot);
        string path = Path.Combine(root.Path, "Missing.toml");
        File.WriteAllText(path, "Name = \"CyA\"");
        SettingsFile file = new(root, "Missing.toml");
        File.Delete(path);

        Assert.Throws<SettingsLoadException>(() => new SettingsLoader().Load(file));
        Assert.Equal(SettingsFileState.Removed, file.State);
    }

    [Fact]
    public void Load_InvalidUtf8_ReturnsLoadingError()
    {
        SettingsRoot root = new(projectRoot);
        string path = Path.Combine(root.Path, "Invalid.toml");
        File.WriteAllBytes(path, new byte[] { 0xC3, 0x28 });
        SettingsFile file = new(root, "Invalid.toml");

        Assert.Throws<SettingsLoadException>(() => new SettingsLoader().Load(file));
    }
}
