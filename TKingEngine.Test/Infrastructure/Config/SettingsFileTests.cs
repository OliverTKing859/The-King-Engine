using System;
using System.IO;
using System.Linq;
using TKingEngine.Infrastructure.Configuration.Discovery;
using Xunit;

namespace TKingEngine.Test.Infrastructure.Config;

public sealed class SettingsFileDiscoveryTests : IDisposable
{
    private readonly string projectRoot = Path.Combine(
        Path.GetTempPath(),
        "TKingEngine.SettingsDiscovery.Tests",
        Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(projectRoot))
            Directory.Delete(projectRoot, recursive: true);
    }

    [Fact]
    public void CreatesMissingSettingsRootAndDiscoversNoFiles()
    {
        var root = new SettingsRoot(projectRoot);

        Assert.True(Directory.Exists(root.Path));
        Assert.Empty(new SettingsFileDiscovery(root).Discover());
    }

    [Fact]
    public void DiscoversOneTomlFile()
    {
        var root = CreateRoot();
        WriteFile(root, "Window.toml");

        SettingsFile file = Assert.Single(new SettingsFileDiscovery(root).Discover());

        Assert.Equal("Window.toml", file.RelativePath);
        Assert.Equal("Window.toml", file.Identity);
        Assert.Equal("Window.toml", file.FileName);
        Assert.Equal(Path.Combine(root.Path, "Window.toml"), file.FullPath);
        Assert.Equal(root.Path, file.RootPath);
        Assert.Equal(SettingsFileState.Discovered, file.State);
        Assert.NotEqual(default, file.LastKnownWrite);
    }

    [Fact]
    public void DiscoversAllTomlFilesRecursivelyAndIgnoresOtherFiles()
    {
        var root = CreateRoot();
        WriteFile(root, "Window.toml");
        WriteFile(root, "Graphics.toml");
        WriteFile(root, "User/Preferences.toml");
        WriteFile(root, "README.md");
        WriteFile(root, "backup.json");
        WriteFile(root, "image.png");

        string[] paths = new SettingsFileDiscovery(root)
            .Discover()
            .Select(file => file.RelativePath)
            .ToArray();

        Assert.Equal(
            new[]
            {
                "Graphics.toml",
                "User" + Path.DirectorySeparatorChar + "Preferences.toml",
                "Window.toml"
            },
            paths);
    }

    [Fact]
    public void DiscoveryIsDeterministic()
    {
        var root = CreateRoot();
        WriteFile(root, "Development/Debug.toml");
        WriteFile(root, "Engine.toml");
        WriteFile(root, "User/Preferences.toml");

        var discovery = new SettingsFileDiscovery(root);
        string[] first = discovery.Discover().Select(file => file.FullPath).ToArray();
        string[] second = discovery.Discover().Select(file => file.FullPath).ToArray();

        Assert.Equal(first, second);
    }

    [Fact]
    public void RepeatedDiscoveryReflectsNewAndRemovedFiles()
    {
        var root = CreateRoot();
        string windowPath = WriteFile(root, "Window.toml");
        string graphicsPath = WriteFile(root, "Graphics.toml");
        var discovery = new SettingsFileDiscovery(root);

        Assert.Equal(2, discovery.Discover().Count);

        string inputPath = WriteFile(root, "Input.toml");
        File.Delete(graphicsPath);

        SettingsFile[] files = discovery.Discover().ToArray();

        Assert.Equal(
            new[] { windowPath, inputPath }
                .OrderBy(path => path, StringComparer.OrdinalIgnoreCase),
            files.Select(file => file.FullPath)
                .OrderBy(path => path, StringComparer.OrdinalIgnoreCase));
        Assert.DoesNotContain(files, file => file.FullPath == graphicsPath);
    }

    [Fact]
    public void DoesNotReturnDuplicatePaths()
    {
        var root = CreateRoot();
        WriteFile(root, "User/Preferences.toml");

        SettingsFile[] files = new SettingsFileDiscovery(root).Discover().ToArray();

        Assert.Equal(files.Length, files.Select(file => file.FullPath).Distinct().Count());
    }

    [Fact]
    public void UsesRelativePathAsIdentityForNestedFiles()
    {
        var root = CreateRoot();
        WriteFile(root, "User/Preferences.toml");
        WriteFile(root, "Development/Preferences.toml");
        SettingsFile[] files = new SettingsFileDiscovery(root).Discover().ToArray();
        SettingsFile userFile = Assert.Single(
            files,
            file => file.FileName == "Preferences.toml"
                && file.RelativePath.StartsWith("User"));
        SettingsFile developmentFile = Assert.Single(
            files,
            file => file.FileName == "Preferences.toml"
                && file.RelativePath.StartsWith("Development"));

        Assert.Equal("User" + Path.DirectorySeparatorChar + "Preferences.toml", userFile.Identity);
        Assert.Equal("Development" + Path.DirectorySeparatorChar + "Preferences.toml", developmentFile.Identity);
        Assert.NotEqual(userFile, developmentFile);
    }

    [Fact]
    public void EqualFullPathsRepresentTheSameFile()
    {
        var root = CreateRoot();
        WriteFile(root, "Window.toml");

        var first = new SettingsFile(root, "Window.toml");
        var second = new SettingsFile(root, "." + Path.DirectorySeparatorChar + "Window.toml");

        Assert.Equal(first, second);
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
    }

    [Fact]
    public void StateTransitionsRepresentProcessingLifecycle()
    {
        var root = CreateRoot();
        WriteFile(root, "Window.toml");
        var file = new SettingsFile(root, "Window.toml");

        file.MarkLoaded();
        file.MarkParsed();
        file.MarkValid();

        Assert.Equal(SettingsFileState.Valid, file.State);
    }

    [Fact]
    public void RemovedFilesCannotResumeProcessing()
    {
        var root = CreateRoot();
        WriteFile(root, "Window.toml");
        var file = new SettingsFile(root, "Window.toml");

        file.MarkRemoved();

        Assert.Equal(SettingsFileState.Removed, file.State);
        Assert.Throws<InvalidOperationException>(file.MarkLoaded);
    }

    [Fact]
    public void RejectsAbsoluteRelativePaths()
    {
        var root = CreateRoot();

        Assert.Throws<ArgumentException>(
            () => new SettingsFile(root, Path.Combine(root.Path, "Window.toml")));
    }

    [Fact]
    public void RejectsPathsOutsideTheSettingsRoot()
    {
        var root = CreateRoot();

        Assert.Throws<ArgumentException>(
            () => new SettingsFile(root, "../Window.toml"));
    }

    private SettingsRoot CreateRoot()
        => new(projectRoot);

    private static string WriteFile(SettingsRoot root, string relativePath)
    {
        string path = Path.Combine(
            root.Path,
            relativePath.Replace('/', Path.DirectorySeparatorChar));
        string? directory = Path.GetDirectoryName(path);

        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        File.WriteAllText(path, string.Empty);
        return Path.GetFullPath(path);
    }
}
