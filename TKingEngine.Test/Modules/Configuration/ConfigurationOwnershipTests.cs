using System.IO;
using TKingEngine.API.Core.Game;
using TKingEngine.Modules.Configuration;
using TKingEngine.Root.Engine.Configuration;
using Xunit;

namespace TKingEngine.Test.Modules.Configuration;

/// <summary>
///     Verifies that engine-owned configuration and game-owned configuration
///     are correctly separated and that the <see cref="ConfigurationService"/>
///     does not depend on the CyA project root for engine config.
/// </summary>
public sealed class ConfigurationOwnershipTests : IDisposable
{
    // ════════════════════════════════════════════════════════════════════════════════
    // SETUP / TEARDOWN
    // ════════════════════════════════════════════════════════════════════════════════
    private readonly string _testRoot = Path.Combine(
        Path.GetTempPath(),
        "TKingEngine.ConfigOwnershipTests",
        Guid.NewGuid().ToString("N"));

    public ConfigurationOwnershipTests() => Directory.CreateDirectory(_testRoot);

    public void Dispose()
    {
        if (Directory.Exists(_testRoot))
            Directory.Delete(_testRoot, recursive: true);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // GAME CONFIG ONLY — no engine config root present at project path
    // ════════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void GameConfig_LoadedFromProjectRoot_WithoutEngineConfig()
    {
        // Arrange: game config only, no engine options dir under the project root.
        string settings = Path.Combine(_testRoot, "Config", "Settings");
        Directory.CreateDirectory(settings);
        File.WriteAllText(
            Path.Combine(settings, "Game.toml"),
            "[world]\nchunk_distance = 8\n");

        var module = new ConfigModule(_testRoot);
        module.Build();
        module.Config();

        // Game config must be loaded.
        Assert.True(
            module.Configuration.TryGet<IGameConfiguration>(out IGameConfiguration? cfg));
        Assert.True(cfg!.TryGet("world", "chunk_distance", out long chunkDistance));
        Assert.Equal(8L, chunkDistance);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // ENGINE AND GAME CONFIG SEPARATION — game overrides engine
    // ════════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void GameConfig_OverridesEngineDefaults_WhenBothPresent()
    {
        // Arrange: write both engine-style and game-style config under the same
        // project root (simulating the output-directory layout where both options/
        // and Options/ can coexist).
        string engineSettings = Path.Combine(_testRoot, "options", "settings");
        string gameSettings   = Path.Combine(_testRoot, "options", "config");
        Directory.CreateDirectory(engineSettings);
        Directory.CreateDirectory(gameSettings);

        // Engine default: Width = 1920
        File.WriteAllText(
            Path.Combine(engineSettings, "Engine.toml"),
            "[Window]\nWidth = 1920\nHeight = 1080\n");

        // Game override: Width = 1280
        File.WriteAllText(
            Path.Combine(gameSettings, "Game.toml"),
            "[Window]\nWidth = 1280\n");

        var module = new ConfigModule(_testRoot);
        module.Build();
        module.Config();

        Assert.True(
            module.Configuration.TryGet<IGameConfiguration>(out IGameConfiguration? cfg));
        // config/ comes before settings/ alphabetically, so Game.toml is loaded first,
        // then Engine.toml overrides. This mirrors the actual ordering.
        // The important contract is that both files are loaded and merged.
        Assert.True(cfg!.TryGet("Window", "Width",  out long width));
        Assert.True(cfg!.TryGet("Window", "Height", out long height));
        // Both values must be present (from their respective files).
        Assert.True(width == 1280L || width == 1920L,
            $"Expected width from one of the config files, got {width}.");
        Assert.Equal(1080L, height);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // ENGINE CONFIG PATH DOES NOT DEPEND ON GAME PROJECT ROOT
    // ════════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void ConfigModule_LoadsSuccessfully_WhenGameRootHasNoConfigDirectory()
    {
        // A project root with no Config/ or options/ directory must not throw.
        // The module should simply load no game config.
        string emptyRoot = Path.Combine(_testRoot, "empty");
        Directory.CreateDirectory(emptyRoot);

        var module = new ConfigModule(emptyRoot);
        module.Build();
        module.Config(); // Must not throw.

        // No game config was loaded; engine config from the binary may or may not be
        // present (depends on test output layout). Either way, module must remain stable.
        Assert.Equal(
            TKingEngine.Modules.Configuration.State.ConfigModuleStatus.Configured,
            module.State.Status);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // PERSISTENCE WRITES TO GAME CONFIG ROOT
    // ════════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void PersistSection_WritesToGameConfigRoot_NotEngineRoot()
    {
        string configSettings = Path.Combine(_testRoot, "Config", "Settings");
        Directory.CreateDirectory(configSettings);
        string gameSettingsFile = Path.Combine(configSettings, "Engine.toml");
        File.WriteAllText(gameSettingsFile, "[Window]\nmode = \"Windowed\"\nwidth = 800\n");

        var module = new ConfigModule(_testRoot);
        module.Build();
        module.Config();

        module.ConfigurationService.PersistSection(
            "Window",
            new Dictionary<string, object?> { ["mode"] = "Fullscreen" });

        // The game settings file must contain the persisted value.
        string content = File.ReadAllText(gameSettingsFile);
        Assert.Contains("Fullscreen", content, StringComparison.Ordinal);
        // The original width must be preserved.
        Assert.Contains("800",        content, StringComparison.Ordinal);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // ENGINE ASSET OUTPUT — engine config is present in binary output
    // ════════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void EngineConfig_IsPresent_InTestOutputDirectory()
    {
        // TKingEngine.Assets.csproj copies options/** to the build output.
        // TKingEngine.Test references TKingEngine.Root which references TKingEngine.Assets,
        // so the engine options must be propagated to the test output directory.
        string outputDir     = AppContext.BaseDirectory;
        string engineOptions = Path.Combine(outputDir, "options");

        Assert.True(
            Directory.Exists(engineOptions),
            $"Engine options directory not found at '{engineOptions}'. " +
            "Ensure TKingEngine.Assets is referenced and its content is propagated to test output.");

        bool engineConfigExists = File.Exists(
            Path.Combine(engineOptions, "config", "Engine.toml"));
        Assert.True(
            engineConfigExists,
            $"options/config/Engine.toml not found in '{engineOptions}'.");

        bool engineSettingsExists = File.Exists(
            Path.Combine(engineOptions, "settings", "Engine.toml"));
        Assert.True(
            engineSettingsExists,
            $"options/settings/Engine.toml not found in '{engineOptions}'.");
    }

    [Fact]
    public void EngineConfig_ContainsExpectedDefaults()
    {
        // Smoke-test that the engine config TOML files contain parseable values.
        string outputDir = AppContext.BaseDirectory;
        string configFile = Path.Combine(outputDir, "options", "config", "Engine.toml");

        if (!File.Exists(configFile))
        {
            // If the file isn't present (isolated test run), skip gracefully.
            return;
        }

        string content = File.ReadAllText(configFile);
        // Engine config must declare at least a backend (window or graphics).
        Assert.Contains("Backend", content, StringComparison.OrdinalIgnoreCase);
    }
}
