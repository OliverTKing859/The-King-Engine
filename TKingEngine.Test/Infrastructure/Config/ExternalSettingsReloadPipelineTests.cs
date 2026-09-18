using System;
using System.IO;
using TKingEngine.API.Module.Window;
using TKingEngine.Composition.Configuration.Mapping;
using TKingEngine.Composition.Configuration.Runtime;
using TKingEngine.Composition.Configuration.Validation;
using TKingEngine.Infrastructure.Configuration.Discovery;
using TKingEngine.Infrastructure.Configuration.HotReload;
using TKingEngine.Internal.Graphics.Config;
using TKingEngine.Internal.Window.Config;
using TKingEngine.Root.Engine.Composition.Reload;
using Xunit;

namespace TKingEngine.Test.Infrastructure.Config;

public sealed class ExternalSettingsReloadPipelineTests : IDisposable
{
    private readonly string projectRoot = Path.Combine(
        Path.GetTempPath(),
        "TKingEngine.ExternalReload.Tests",
        Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(projectRoot))
            Directory.Delete(projectRoot, recursive: true);
    }

    [Fact]
    public void ValidUnchangedCandidateDoesNotCreateACommit()
    {
        SettingsRoot root = new(projectRoot);
        WriteEngine(root, "Windowed", 1920, 1080);
        RuntimeSettingsState current = CreateState(WindowMode.Windowed, 1920, 1080);
        var snapshot = RuntimeSettingsSnapshot.CreateInitial(current);
        var pipeline = new ExternalSettingsReloadPipeline(root, snapshot, null, null);

        SettingsReloadOutcome processed = pipeline.Process(new StableSettingsChange(
            SettingsFileChangeType.Changed,
            "Engine.toml"));

        Assert.True(processed.Succeeded);
        Assert.False(processed.RuntimeStateChanged);
        Assert.Null(snapshot.Previous);
        Assert.Same(current, snapshot.Current);
    }

    [Fact]
    public void InvalidCandidateDoesNotCommit()
    {
        SettingsRoot root = new(projectRoot);
        WriteEngine(root, "Windowed", -500, 1080);
        RuntimeSettingsState current = CreateState(WindowMode.Windowed, 1920, 1080);
        var snapshot = RuntimeSettingsSnapshot.CreateInitial(current);
        var pipeline = new ExternalSettingsReloadPipeline(root, snapshot, null, null);

        SettingsReloadOutcome outcome = pipeline.Process(
            new StableSettingsChange(
                SettingsFileChangeType.Changed,
                "Engine.toml"));

        Assert.False(outcome.Succeeded);
        Assert.Equal(SettingsFailureStage.Validation, outcome.FailureStage);
        Assert.Null(snapshot.Previous);
        Assert.Same(current, snapshot.Current);
    }

    [Fact]
    public void ValidWindowChangeRequiresAnActivationOwnerBeforeCommit()
    {
        SettingsRoot root = new(projectRoot);
        WriteEngine(root, "BorderlessFullscreen", 2560, 1440);
        RuntimeSettingsState current = CreateState(WindowMode.Windowed, 1920, 1080);
        var snapshot = RuntimeSettingsSnapshot.CreateInitial(current);
        var pipeline = new ExternalSettingsReloadPipeline(root, snapshot, null, null);

        SettingsReloadOutcome outcome = pipeline.Process(
            new StableSettingsChange(
                SettingsFileChangeType.Changed,
                "Engine.toml"));

        Assert.False(outcome.Succeeded);
        Assert.Equal(SettingsFailureStage.Apply, outcome.FailureStage);
        Assert.Null(snapshot.Previous);
        Assert.Same(current, snapshot.Current);
    }

    [Fact]
    public void ParseFailureReturnsParseStageAndKeepsCurrentState()
    {
        SettingsRoot root = new(projectRoot);
        File.WriteAllText(Path.Combine(root.Path, "Engine.toml"), "[Window\nMode = \"Windowed\"");
        RuntimeSettingsState current = CreateState(WindowMode.Windowed, 1920, 1080);
        var snapshot = RuntimeSettingsSnapshot.CreateInitial(current);
        var pipeline = new ExternalSettingsReloadPipeline(root, snapshot, null, null);

        SettingsReloadOutcome outcome = pipeline.Process(new StableSettingsChange(
            SettingsFileChangeType.Changed,
            "Engine.toml"));

        Assert.False(outcome.Succeeded);
        Assert.Equal(SettingsFailureStage.Parse, outcome.FailureStage);
        Assert.Same(current, snapshot.Current);
    }

    [Fact]
    public void DeletedEngineFileReturnsFileSystemFailure()
    {
        SettingsRoot root = new(projectRoot);
        RuntimeSettingsState current = CreateState(WindowMode.Windowed, 1920, 1080);
        var snapshot = RuntimeSettingsSnapshot.CreateInitial(current);
        var pipeline = new ExternalSettingsReloadPipeline(root, snapshot, null, null);

        SettingsReloadOutcome outcome = pipeline.Process(new StableSettingsChange(
            SettingsFileChangeType.Deleted,
            "Engine.toml"));

        Assert.False(outcome.Succeeded);
        Assert.Equal(SettingsFailureStage.FileSystem, outcome.FailureStage);
        Assert.Same(current, snapshot.Current);
    }

    private static RuntimeSettingsState CreateState(
        WindowMode mode,
        int width,
        int height)
    {
        var mapped = new MappedEngineSettings(
            new WindowConfig
            {
                Mode = mode,
                Width = width,
                Height = height
            },
            new GraphicsConfig());

        return RuntimeSettingsStateFactory.Create(
            new ValidatedEngineSettings(mapped));
    }

    private static void WriteEngine(
        SettingsRoot root,
        string mode,
        int width,
        int height)
        => File.WriteAllText(
            Path.Combine(root.Path, "Engine.toml"),
            $"[Window]\nMode = \"{mode}\"\nWidth = {width}\nHeight = {height}\n");
}
