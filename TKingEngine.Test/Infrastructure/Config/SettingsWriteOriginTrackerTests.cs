using System;
using System.IO;
using TKingEngine.Infrastructure.Configuration.Discovery;
using TKingEngine.Root.Engine.Composition.Reload;
using Xunit;

namespace TKingEngine.Test.Infrastructure.Config;

public sealed class SettingsWriteOriginTrackerTests : IDisposable
{
    private readonly string projectRoot = Path.Combine(
        Path.GetTempPath(),
        "TKingEngine.SettingsWriteOrigin.Tests",
        Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(projectRoot))
            Directory.Delete(projectRoot, recursive: true);
    }

    [Fact]
    public void RecognizesTheExpectedOwnWriteContent()
    {
        SettingsRoot root = new(projectRoot);
        File.WriteAllText(Path.Combine(root.Path, "Engine.toml"), "[Window]\nMode = \"Windowed\"");
        var tracker = new SettingsWriteOriginTracker(root);

        tracker.RegisterOwnWrite("Engine.toml");

        Assert.True(tracker.IsOwnWrite("Engine.toml"));
    }

    [Fact]
    public void ExternalContentInvalidatesTheOwnWriteExpectation()
    {
        SettingsRoot root = new(projectRoot);
        string path = Path.Combine(root.Path, "Engine.toml");
        File.WriteAllText(path, "[Window]\nMode = \"Windowed\"");
        var tracker = new SettingsWriteOriginTracker(root);
        tracker.RegisterOwnWrite("Engine.toml");
        File.WriteAllText(path, "[Window]\nMode = \"BorderlessFullscreen\"");

        Assert.False(tracker.IsOwnWrite("Engine.toml"));
    }
}
