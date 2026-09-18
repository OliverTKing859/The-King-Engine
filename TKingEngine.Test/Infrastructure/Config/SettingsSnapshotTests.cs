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

public sealed class SettingsSnapshotTests : IDisposable
{
    private readonly string projectRoot = Path.Combine(
        Path.GetTempPath(),
        "TKingEngine.SettingsSnapshot.Tests",
        Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(projectRoot))
            Directory.Delete(projectRoot, recursive: true);
    }

    [Fact]
    public void InitialSnapshotHasNoPreviousAndTheInitialCurrentState()
    {
        RuntimeSettingsState initial = CreateState(1920, 1080, WindowMode.Windowed);
        var snapshot = RuntimeSettingsSnapshot.CreateInitial(initial);

        Assert.Null(snapshot.Previous);
        Assert.Same(initial, snapshot.Current);
    }

    [Fact]
    public void CommitMovesCurrentToPreviousAsOneSnapshotChange()
    {
        RuntimeSettingsState first = CreateState(1920, 1080, WindowMode.Windowed);
        RuntimeSettingsState second = CreateState(
            1920,
            1080,
            WindowMode.BorderlessFullscreen);
        var snapshot = RuntimeSettingsSnapshot.CreateInitial(first);

        snapshot.Commit(second);

        Assert.Same(first, snapshot.Previous);
        Assert.Same(second, snapshot.Current);
    }

    [Fact]
    public void PreviousAndCurrentRemainIndependentSnapshots()
    {
        RuntimeSettingsState first = CreateState(1920, 1080, WindowMode.Windowed);
        RuntimeSettingsState second = CreateState(2560, 1440, WindowMode.Windowed);
        var snapshot = RuntimeSettingsSnapshot.CreateInitial(first);

        snapshot.Commit(second);

        Assert.Equal(1920, snapshot.Previous!.Window.Width);
        Assert.Equal(2560, snapshot.Current.Window.Width);
        Assert.NotSame(snapshot.Previous, snapshot.Current);
    }

    [Fact]
    public void InvalidCandidateDoesNotCommit()
    {
        RuntimeSettingsState current = CreateState(1920, 1080, WindowMode.Windowed);
        var snapshot = RuntimeSettingsSnapshot.CreateInitial(current);
        var invalid = SettingsValidationResult.Invalid(
            new[]
            {
                new SettingsValidationError(
                    null,
                    "Window",
                    "Width",
                    -500,
                    "Width > 0",
                    "Window width must be greater than zero.")
            });

        if (invalid.IsValid)
            snapshot.Commit(RuntimeSettingsStateFactory.Create(invalid.ValidatedSettings!));

        Assert.Null(snapshot.Previous);
        Assert.Same(current, snapshot.Current);
    }

    [Fact]
    public void EqualStatesCanBeStoredWithoutInventingAChange()
    {
        RuntimeSettingsState first = CreateState(1920, 1080, WindowMode.Windowed);
        RuntimeSettingsState equal = CreateState(1920, 1080, WindowMode.Windowed);
        var snapshot = RuntimeSettingsSnapshot.CreateInitial(first);

        snapshot.Commit(equal);

        Assert.Same(first, snapshot.Previous);
        Assert.Same(equal, snapshot.Current);
        Assert.Equal(
            snapshot.Previous!.Window,
            snapshot.Current.Window);
    }

    [Fact]
    public void FullPipelineCreatesTheInitialSnapshotFromValidatedData()
    {
        SettingsRoot root = new(projectRoot);
        string path = Path.Combine(root.Path, "Engine.toml");
        File.WriteAllText(
            path,
            "[Window]\nMode = \"BorderlessFullscreen\"\n"
            + "Width = 1920\nHeight = 1080\n");

        SettingsFile file = Assert.Single(new SettingsFileDiscovery(root).Discover());
        string rawContent = new SettingsLoader().Load(file);
        ConfigurationDocument document = new SettingsParser().Parse(file, rawContent);
        MappedEngineSettings mapped = new EngineSettingsMapper().Map(document);
        SettingsValidationResult validation = new EngineSettingsValidator().Validate(
            mapped,
            file.RelativePath);
        RuntimeSettingsState state = RuntimeSettingsStateFactory.Create(
            validation.ValidatedSettings!);
        var snapshot = RuntimeSettingsSnapshot.CreateInitial(state);

        Assert.Null(snapshot.Previous);
        Assert.Equal(WindowMode.BorderlessFullscreen, snapshot.Current.Window.Mode);
        Assert.Equal(1920, snapshot.Current.Window.Width);
    }

    private static RuntimeSettingsState CreateState(
        int width,
        int height,
        WindowMode mode)
    {
        var mapped = new MappedEngineSettings(
            new WindowConfig
            {
                Width = width,
                Height = height,
                Mode = mode
            },
            new GraphicsConfig());

        return RuntimeSettingsStateFactory.Create(
            new ValidatedEngineSettings(mapped));
    }
}
