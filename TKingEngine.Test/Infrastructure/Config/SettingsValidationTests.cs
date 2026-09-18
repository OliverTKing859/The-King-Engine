using System;
using System.IO;
using System.Linq;
using TKingEngine.Composition.Configuration.Mapping;
using TKingEngine.Composition.Configuration.Validation;
using TKingEngine.Infrastructure.Configuration.Discovery;
using TKingEngine.Infrastructure.Configuration.Loading;
using TKingEngine.Infrastructure.Configuration.Models;
using TKingEngine.Infrastructure.Configuration.Parsing;
using TKingEngine.Internal.Graphics.Config;
using TKingEngine.Internal.Window.Config;
using Xunit;

namespace TKingEngine.Test.Infrastructure.Config;

public sealed class SettingsValidationTests : IDisposable
{
    private readonly string projectRoot = Path.Combine(
        Path.GetTempPath(),
        "TKingEngine.SettingsValidation.Tests",
        Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(projectRoot))
            Directory.Delete(projectRoot, recursive: true);
    }

    [Fact]
    public void AcceptsPositiveWindowDimensions()
    {
        MappedEngineSettings settings = CreateSettings(1920, 1080);

        SettingsValidationResult result = Validate(settings);

        Assert.True(result.IsValid);
        Assert.Same(settings, result.ValidatedSettings!.Value);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void RejectsNonPositiveWidth()
    {
        SettingsValidationResult result = Validate(CreateSettings(-500, 1080));

        var error = Assert.Single(result.Errors);
        Assert.False(result.IsValid);
        Assert.Null(result.ValidatedSettings);
        Assert.Equal("Window", error.Section);
        Assert.Equal("Width", error.Key);
        Assert.Equal(-500, error.Value);
        Assert.Equal("Width > 0", error.Rule);
    }

    [Fact]
    public void RejectsNonPositiveHeight()
    {
        SettingsValidationResult result = Validate(CreateSettings(1920, 0));

        var error = Assert.Single(result.Errors);

        Assert.Equal("Height", error.Key);
        Assert.Equal(0, error.Value);
    }

    [Fact]
    public void CollectsMultipleValidationErrors()
    {
        SettingsValidationResult result = Validate(CreateSettings(-500, 0));

        Assert.False(result.IsValid);
        Assert.Equal(2, result.Errors.Count);
        Assert.Contains(result.Errors, error => error.Key == "Width");
        Assert.Contains(result.Errors, error => error.Key == "Height");
    }

    [Fact]
    public void ValidationDoesNotRepairTheCandidate()
    {
        MappedEngineSettings settings = CreateSettings(-500, 0);

        _ = Validate(settings);

        Assert.Equal(-500, settings.Window.Width);
        Assert.Equal(0, settings.Window.Height);
    }

    [Fact]
    public void InvalidCandidateDoesNotReplaceExistingValidCandidate()
    {
        MappedEngineSettings current = CreateSettings(1280, 720);
        MappedEngineSettings invalidCandidate = CreateSettings(-500, 0);

        SettingsValidationResult result = Validate(invalidCandidate);
        MappedEngineSettings afterValidation = result.IsValid
            ? result.ValidatedSettings!.Value
            : current;

        Assert.False(result.IsValid);
        Assert.Same(current, afterValidation);
        Assert.Equal(1280, afterValidation.Window.Width);
        Assert.Equal(720, afterValidation.Window.Height);
    }

    [Fact]
    public void MappingThenValidationRejectsNegativeTypedValue()
    {
        SettingsRoot root = new(projectRoot);
        string path = Path.Combine(root.Path, "Engine.toml");
        File.WriteAllText(path, "[Window]\nWidth = -500\nHeight = 1080\n");
        SettingsFile file = new(root, "Engine.toml");
        string rawContent = new SettingsLoader().Load(file);
        ConfigurationDocument document = new SettingsParser().Parse(file, rawContent);
        MappedEngineSettings mapped = new EngineSettingsMapper().Map(document);

        SettingsValidationResult result = Validate(mapped, file.RelativePath);

        Assert.False(result.IsValid);
        Assert.Equal(file.RelativePath, Assert.Single(result.Errors).FilePath);
    }

    private static MappedEngineSettings CreateSettings(int width, int height)
        => new(
            new WindowConfig
            {
                Width = width,
                Height = height
            },
            new GraphicsConfig());

    private static SettingsValidationResult Validate(
        MappedEngineSettings settings,
        string? filePath = null)
        => new EngineSettingsValidator().Validate(settings, filePath);
}
