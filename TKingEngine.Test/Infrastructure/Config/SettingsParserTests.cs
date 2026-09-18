using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TKingEngine.Infrastructure.Configuration.Discovery;
using TKingEngine.Infrastructure.Configuration.Loading;
using TKingEngine.Infrastructure.Configuration.Models;
using TKingEngine.Infrastructure.Configuration.Parsing;
using Xunit;

namespace TKingEngine.Test.Infrastructure.Config;

public sealed class SettingsParserTests : IDisposable
{
    private readonly string projectRoot = Path.Combine(
        Path.GetTempPath(),
        "TKingEngine.SettingsParser.Tests",
        Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(projectRoot))
            Directory.Delete(projectRoot, recursive: true);
    }

    [Fact]
    public void ParsesSimpleScalars()
    {
        ConfigurationDocument document = Parse(
            "Name = \"CyA\"\nWidth = 1920\nVSync = true\n");

        Assert.Equal("CyA", Scalar(document, "Name"));
        Assert.Equal(1920L, Convert.ToInt64(Scalar(document, "Width")));
        Assert.Equal(true, Scalar(document, "VSync"));
    }

    [Fact]
    public void ParsesTablesAndNestedTables()
    {
        ConfigurationDocument document = Parse(
            "[Window]\nMode = \"Borderless\"\n\n[User.Preferences]\nTheme = \"Dark\"\n");

        var window = Assert.IsType<ConfigurationTable>(document.Root.Values["Window"]);
        var user = Assert.IsType<ConfigurationTable>(document.Root.Values["User"]);
        var preferences = Assert.IsType<ConfigurationTable>(user.Values["Preferences"]);

        Assert.Equal("Borderless", Scalar(window, "Mode"));
        Assert.Equal("Dark", Scalar(preferences, "Theme"));
    }

    [Fact]
    public void ParsesArraysWithoutInterpretingValues()
    {
        ConfigurationDocument document = Parse(
            "Modes = [\"Windowed\", \"Fullscreen\"]\n");

        var array = Assert.IsType<ConfigurationArray>(document.Root.Values["Modes"]);

        Assert.Equal(2, array.Values.Count);
        Assert.Equal("Windowed", Assert.IsType<ConfigurationScalar>(array.Values[0]).Value);
        Assert.Equal("Fullscreen", Assert.IsType<ConfigurationScalar>(array.Values[1]).Value);
    }

    [Fact]
    public void ParsesEmptyTomlAsAnEmptyRootTable()
    {
        ConfigurationDocument document = Parse(string.Empty);

        Assert.Empty(document.Root.Values);
    }

    [Fact]
    public void ReportsInvalidTomlAsAParsingErrorAndMarksFileInvalid()
    {
        SettingsFile file = CreateFile("[Window\nMode = \"Borderless\"\n");
        string rawContent = new SettingsLoader().Load(file);

        var exception = Assert.Throws<SettingsParseException>(
            () => new SettingsParser().Parse(file, rawContent));

        Assert.Contains(file.RelativePath, exception.Message);
        Assert.Equal(SettingsFileState.Invalid, file.State);
    }

    [Fact]
    public void LoaderAndParserWorkTogetherForNestedFiles()
    {
        SettingsFile file = CreateFile(
            "[camera]\ninvert_x = false\nsensitivity = 0.0025\n",
            "User/Preferences.toml");

        string rawContent = new SettingsLoader().Load(file);
        ConfigurationDocument document = new SettingsParser().Parse(file, rawContent);

        Assert.Equal(SettingsFileState.Parsed, file.State);
        var camera = Assert.IsType<ConfigurationTable>(document.Root.Values["camera"]);
        Assert.Equal(false, Scalar(camera, "invert_x"));
        Assert.Equal(0.0025d, Convert.ToDouble(Scalar(camera, "sensitivity")), 6);
    }

    [Fact]
    public void MissingFileProducesASeparateLoadingError()
    {
        SettingsRoot root = new(projectRoot);
        string path = Path.Combine(root.Path, "Missing.toml");
        File.WriteAllText(path, "Name = \"CyA\"");
        SettingsFile file = new(root, "Missing.toml");
        File.Delete(path);

        var exception = Assert.Throws<SettingsLoadException>(
            () => new SettingsLoader().Load(file));

        Assert.Contains(file.RelativePath, exception.Message);
        Assert.Equal(SettingsFileState.Removed, file.State);
    }

    [Fact]
    public void LoadsTheCurrentGameSettingsShape()
    {
        ConfigurationDocument document = Parse(
            "# Runtime-changeable CyA settings.\n\n"
            + "[camera]\n"
            + "invert_x = false\n"
            + "invert_y = false\n"
            + "sensitivity = 0.0025\n");

        var camera = Assert.IsType<ConfigurationTable>(document.Root.Values["camera"]);

        Assert.Equal(3, camera.Values.Count);
        Assert.Contains("invert_x", camera.Values.Keys);
        Assert.Contains("invert_y", camera.Values.Keys);
        Assert.Contains("sensitivity", camera.Values.Keys);
    }

    private ConfigurationDocument Parse(string content, string relativePath = "Settings.toml")
    {
        SettingsFile file = CreateFile(content, relativePath);
        string rawContent = new SettingsLoader().Load(file);
        return new SettingsParser().Parse(file, rawContent);
    }

    private SettingsFile CreateFile(
        string content,
        string relativePath = "Settings.toml")
    {
        SettingsRoot root = new(projectRoot);
        string path = Path.Combine(
            root.Path,
            relativePath.Replace('/', Path.DirectorySeparatorChar));
        string? directory = Path.GetDirectoryName(path);

        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        File.WriteAllText(path, content);
        return new SettingsFile(root, relativePath);
    }

    private static object? Scalar(ConfigurationDocument document, string key)
        => Scalar(document.Root, key);

    private static object? Scalar(ConfigurationTable table, string key)
        => Assert.IsType<ConfigurationScalar>(table.Values[key]).Value;
}
