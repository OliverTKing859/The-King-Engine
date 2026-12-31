using Xunit;

using TKingEngine.API.Core.Game;

using TKingEngine.Modules.Configuration;

namespace TKingEngine.Tests.Modules.Configuration;

/// <summary>
///     Verifies that engine-owned configuration and game-owned configuration are separated by
///     folder, and that <see cref="ConfigurationService"/> no longer depends on a game project
///     root. File names describe the role, the folder decides the owner.
/// </summary>
public sealed class ConfigurationOwnershipTests : IDisposable
{
    // ════════════════════════════════════════════════════════════════════════════════
    // SETUP / TEARDOWN
    // ════════════════════════════════════════════════════════════════════════════════
    private readonly string _testRoot = Path.Combine(
        Path.GetTempPath(),
        "TKingEngine.ConfigOwnershipTests",
        Guid.NewGuid().ToString("N")
        );

    public ConfigurationOwnershipTests() => Directory.CreateDirectory(_testRoot);

    public void Dispose()
    {
        if (Directory.Exists(_testRoot))
            Directory.Delete(_testRoot, recursive: true);
    }

    // ═══ GAME CONFIG ONLY — no engine configuration present.

    [Fact]
    public void GameConfig_LoadedFromGameRoot_WithoutEngineConfig()
    {
        string gameRoot = Path.Combine(
            _testRoot,
            "game",
            "options"
            );
        Write(Path.Combine(
            gameRoot,
            "settings",
            "GameSettings.toml"
            ), "[world]\nchunk_distance = 8\n"
        );

        var module = new ConfigModule(new ConfigurationRoots(null, gameRoot));
        module.Build();
        module.Configure();

        Assert.True(
            module.Configuration.TryGet<IGameConfiguration>(out IGameConfiguration? cfg)
            );
        Assert.True(cfg!.TryGet(
            "world",
            "chunk_distance",
            out long chunkDistance
            )
        );
        Assert.Equal(8L, chunkDistance);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // ENGINE AND GAME CONFIG SEPARATION
    // ════════════════════════════════════════════════════════════════════════════════
    // ═══ Game overrides engine.

    [Fact]
    public void GameConfig_OverridesEngineDefaults_WhenBothPresent()
    {
        string engineRoot = Path.Combine(
            _testRoot,
            "engine",
            "options"
            );
        string gameRoot   = Path.Combine(
            _testRoot,
            "game",
            "options"
            );

        Write(Path.Combine(
            engineRoot,
            "settings",
            "EngineSettingsDefault.toml"
            ),
            "[Window]\nWidth = 1920\nHeight = 1080\n"
        );
        Write(Path.Combine(
            gameRoot,
            "config",
            "GameConfig.toml"
            ), "[Window]\nWidth = 1280\n"
        );

        var module = new ConfigModule(new ConfigurationRoots(engineRoot, gameRoot));
        module.Build();
        module.Configure();

        Assert.True(
            module.Configuration.TryGet<IGameConfiguration>(out IGameConfiguration? cfg)
            );

        // ═══ Game values override engine defaults; untouched engine values stay in effect.
        Assert.True(cfg!.TryGet(
            "Window",
            "Width",
            out long width
            )
        );
        Assert.True(cfg!.TryGet(
            "Window",
            "Height",
            out long height
            )
        );
        Assert.Equal(1280L, width);
        Assert.Equal(1080L, height);
    }

    [Fact]
    public void NestedTables_MergeWithoutDroppingEngineValues()
    {
        string engineRoot = Path.Combine(
            _testRoot,
            "engine",
            "options"
            );
        string gameRoot   = Path.Combine(
            _testRoot,
            "game",
            "options"
            );

        Write(Path.Combine(
            engineRoot,
            "settings",
            "EngineSettingsDefault.toml"
            ),
            "[Graphics]\nVSync = true\nHz = 60\n"
        );
        Write(Path.Combine(
            gameRoot,
            "settings",
            "GameSettings.toml"
            ), "[Graphics]\nVSync = false\n"
        );

        var module = new ConfigModule(new ConfigurationRoots(engineRoot, gameRoot));
        module.Build();
        module.Configure();

        Assert.True(
            module.Configuration.TryGet<IGameConfiguration>(out IGameConfiguration? cfg)
            );
        Assert.True(cfg!.TryGet(
            "Graphics",
            "VSync",
            out bool vsync
            )
        );
        Assert.False(vsync);
        Assert.True(cfg!.TryGet(
            "Graphics",
            "Hz",
            out long hz
            )
        );
        Assert.Equal(60L, hz);
    }

    [Fact]
    public void GameSideEngineOverride_OverridesEngineDefaults()
    {
        string engineRoot = Path.Combine(
            _testRoot,
            "engine",
            "options"
            );
        string gameRoot   = Path.Combine(
            _testRoot,
            "game",
            "options"
            );

        Write(Path.Combine(
            engineRoot,
            "config",
            "EngineConfigDefault.toml"
            ),
            "[Graphics]\nBackend = \"Vulkan\"\n"
        );
        Write(Path.Combine(
            gameRoot,
            "config",
            "EngineConfigOverride.toml"
            ),
            "[Graphics]\nBackend = \"OpenGL\"\n"
        );

        var module = new ConfigModule(new ConfigurationRoots(engineRoot, gameRoot));
        module.Build();
        module.Configure();

        Assert.True(
            module.Configuration.TryGet<IGameConfiguration>(out IGameConfiguration? cfg)
            );
        Assert.True(cfg!.TryGet(
            "Graphics",
            "Backend",
            out string? backend
            )
        );
        Assert.Equal("OpenGL", backend);

        // ═══ The engine default file stays untouched.
        Assert.Contains("Vulkan",
            File.ReadAllText(Path.Combine(
                engineRoot,
                "config",
                "EngineConfigDefault.toml"
                )
            ),
            StringComparison.Ordinal
        );
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // GAME CONFIGURATION IS OPTIONAL
    // ════════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void ConfigModule_LoadsSuccessfully_WhenGameRootHasNoConfigDirectory()
    {
        string emptyRoot = Path.Combine(_testRoot, "empty");
        Directory.CreateDirectory(emptyRoot);

        var module = new ConfigModule(new ConfigurationRoots(null, emptyRoot));
        module.Build();
        module.Configure(); // Must not throw.

        Assert.Equal(
            TKingEngine.Modules.Configuration.State.ConfigModuleStatus.Configured,
            module.State.Status
            );
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // GAME-SIDE ENGINE SETTINGS ARE NOT ENGINE DEFAULTS
    // ════════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void GameSideEngineSettings_OverrideDefaults_ButStayInTheGameFolder()
    {
        string engineRoot = Path.Combine(
            _testRoot,
            "engine",
            "options"
            );
        string gameRoot   = Path.Combine(
            _testRoot,
            "game",
            "options"
            );

        Write(Path.Combine(
            engineRoot,
            "settings",
            "EngineSettingsDefault.toml"
            ),
            "[Window]\nMode = \"Windowed\"\n"
        );
        Write(Path.Combine(
            gameRoot,
            "settings",
            "EngineSettingsOverride.toml"
            ),
            "[Window]\nMode = \"Fullscreen\"\n"
        );

        var module = new ConfigModule(new ConfigurationRoots(engineRoot, gameRoot));
        module.Build();
        module.Configure();

        Assert.True(
            module.Configuration.TryGet<IGameConfiguration>(out IGameConfiguration? cfg)
            );
        Assert.True(cfg!.TryGet(
            "Window",
            "Mode",
            out string? mode
            )
        );
        Assert.Equal("Fullscreen", mode);

        Assert.Contains("Windowed",
            File.ReadAllText(Path.Combine(
                engineRoot,
                "settings",
                "EngineSettingsDefault.toml"
                )
            ),
            StringComparison.Ordinal
        );
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // PERSISTENCE WRITES TO THE GAME ROOT
    // ════════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void PersistSection_WritesToGameConfigRoot_NotEngineRoot()
    {
        string engineRoot = Path.Combine(
            _testRoot,
            "engine",
            "options"
            );
        string gameRoot   = Path.Combine(
            _testRoot,
            "game",
            "options"
            );

        Write(Path.Combine(
            engineRoot,
            "settings",
            "EngineSettingsDefault.toml"
            ),
            "[Window]\nmode = \"Windowed\"\n"
        );
        string gameOverrideFile = Path.Combine(
            gameRoot,
            "settings",
            "EngineSettingsOverride.toml"
            );
        Write(gameOverrideFile, "[Window]\nmode = \"Windowed\"\nwidth = 800\n");

        var module = new ConfigModule(new ConfigurationRoots(engineRoot, gameRoot));
        module.Build();
        module.Configure();

        module.ConfigurationService.PersistSection(
            "Window",
            new Dictionary<string, object?> { ["mode"] = "Fullscreen" }
            );

        string content = File.ReadAllText(gameOverrideFile);
        Assert.Contains(
            "Fullscreen",
            content,
            StringComparison.Ordinal
            );
        Assert.Contains(
            "800",
            content,
            StringComparison.Ordinal
            );

        Assert.DoesNotContain("Fullscreen",
            File.ReadAllText(Path.Combine(
                engineRoot,
                "settings",
                "EngineSettingsDefault.toml"
                )
            ),
            StringComparison.Ordinal
        );
    }

    [Fact]
    public void PersistSection_CreatesTheOverrideFileWhenItDoesNotExist()
    {
        string engineRoot = Path.Combine(
            _testRoot,
            "engine",
            "options"
            );
        string gameRoot   = Path.Combine(
            _testRoot,
            "game",
            "options"
            );

        Write(Path.Combine(
            engineRoot,
            "settings",
            "EngineSettingsDefault.toml"
            ),
            "[Window]\nWidth = 1280\n"
        );
        Write(Path.Combine(
            gameRoot,
            "settings",
            "GameSettings.toml"
            ),
            "[world]\nchunk_distance = 16\n"
        );

        var module = new ConfigModule(new ConfigurationRoots(engineRoot, gameRoot));
        module.Build();
        module.Configure();

        module.ConfigurationService.PersistSection(
            "Window",
            new Dictionary<string, object?> { ["Mode"] = "BorderlessWindowed" }
            );

        string created = Path.Combine(
            gameRoot,
            "settings",
            "EngineSettingsOverride.toml"
            );
        Assert.True(File.Exists(created), $"Expected persistence file '{created}'.");
        Assert.Contains("BorderlessWindowed",
            File.ReadAllText(created),
            StringComparison.Ordinal
        );
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // HOT RELOAD KEEPS ENGINE DEFAULTS
    // ════════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void Reload_RebuildsEngineDefaults_AndGameOverrides()
    {
        string engineRoot = Path.Combine(
            _testRoot,
            "engine",
            "options"
            );
        string gameRoot   = Path.Combine(
            _testRoot,
            "game",
            "options"
            );

        Write(Path.Combine(
            engineRoot,
            "settings",
            "EngineSettingsDefault.toml"
            ),
            "[Graphics]\nVSync = true\nHz = 60\n"
        );
        string gameSettingsFile = Path.Combine(
            gameRoot,
            "settings",
            "GameSettings.toml"
            );
        Write(gameSettingsFile, "[Graphics]\nVSync = false\n");

        var service = new ConfigurationService(new ConfigurationRoots(engineRoot, gameRoot));
        var manager = new TKingEngine.Modules.Configuration.Manager.ConfigManager(
            new TKingEngine.Modules.Configuration.Registry.ConfigRegistry(),
            new TKingEngine.Modules.Configuration.State.ConfigState()
            );

        service.LoadStartupConfiguration(manager);
        Assert.True(manager.TryGet<IGameConfiguration>(out IGameConfiguration? first));
        Assert.True(first!.TryGet(
            "Graphics",
            "Hz",
            out long firstHz
            )
        );
        Assert.Equal(60L, firstHz);

        File.WriteAllText(gameSettingsFile, "[Graphics]\nVSync = true\n");
        service.LoadStartupConfiguration(manager);

        Assert.True(manager.TryGet<IGameConfiguration>(out IGameConfiguration? reloaded));
        Assert.True(reloaded!.TryGet(
            "Graphics",
            "Hz",
            out long reloadedHz
            )
        );
        Assert.Equal(60L, reloadedHz);
        Assert.True(reloaded.TryGet(
            "Graphics",
            "VSync",
            out bool vsync
            )
        );
        Assert.True(vsync);

        service.Dispose();
    }

    [Fact]
    public void Watcher_ObservesGameRootOnly()
    {
        string engineRoot = Path.Combine(
            _testRoot,
            "engine",
            "options"
            );
        string gameRoot   = Path.Combine(
            _testRoot,
            "game",
            "options"
            );

        Write(Path.Combine(
            engineRoot,
            "settings",
            "EngineSettingsDefault.toml"
            ), "[Window]\nWidth = 1280\n"
        );
        Write(Path.Combine(
            gameRoot,
            "settings",
            "GameSettings.toml"
            ), "[world]\nchunk_distance = 16\n"
        );

        var service = new ConfigurationService(new ConfigurationRoots(engineRoot, gameRoot));
        var manager = new TKingEngine.Modules.Configuration.Manager.ConfigManager(
            new TKingEngine.Modules.Configuration.Registry.ConfigRegistry(),
            new TKingEngine.Modules.Configuration.State.ConfigState()
            );

        service.LoadStartupConfiguration(manager);
        service.Activate(manager);

        Assert.Equal(gameRoot, service.WatchedConfigurationRoot);
        Assert.NotEqual(engineRoot, service.WatchedConfigurationRoot);

        service.Dispose();
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // ENGINE ASSET OUTPUT
    // ════════════════════════════════════════════════════════════════════════════════
    // ═══ Engine configuration ships below the engine asset root.

    [Fact]
    public void EngineConfig_IsPresent_InEngineAssetOutputDirectory()
    {
        // ═══ TKingEngine.Assets.csproj copies its options/ below engine-assets/options/ so a
        // ═══ game's own options/ folder never collides with engine defaults.
        string outputDir     = AppContext.BaseDirectory;
        string engineOptions = Path.Combine(
            outputDir,
            "engine-assets",
            "options"
            );

        Assert.True(
            Directory.Exists(engineOptions),
            $"Engine options directory not found at '{engineOptions}'. " +
            "Ensure TKingEngine.Assets is referenced and its content is propagated to test output."
            );

        Assert.True(
            File.Exists(Path.Combine(
                engineOptions,
                "config",
                "EngineConfigDefault.toml"
                )
            ),
            $"engine-assets/options/config/EngineConfigDefault.toml not found in '{engineOptions}'."
            );

        Assert.True(
            File.Exists(Path.Combine(
                engineOptions,
                "settings",
                "EngineSettingsDefault.toml"
                )
            ),
            $"engine-assets/options/settings/EngineSettingsDefault.toml not found in '{engineOptions}'."
            );
    }

    [Fact]
    public void EngineConfig_ContainsExpectedDefaults()
    {
        // ═══ Smoke-test that the engine configuration TOML file contains parseable values.
        string configFile = Path.Combine(
            AppContext.BaseDirectory,
            "engine-assets",
            "options",
            "config",
            "EngineConfigDefault.toml"
            );

        if (!File.Exists(configFile))
        {
            // ═══ If the file isn't present (isolated test run), skip gracefully.
            return;
        }

        string content = File.ReadAllText(configFile);
        // ═══ Provider and GPU API selection moved to boot/EngineBootDefault.toml.
        // ═══ The runtime config file must NOT contain backend/provider keys any longer.
        Assert.DoesNotContain(
            "Backend",
            content,
            StringComparison.OrdinalIgnoreCase
            );
        // ═══ Runtime config must still contain at least one runtime-controllable value.
        Assert.Contains(
            "Enable",
            content,
            StringComparison.OrdinalIgnoreCase
            );
    }

    [Fact]
    public void EngineBootDefault_ContainsExpectedProviders()
    {
        // ═══ Smoke-test that the engine bootstrap TOML file contains the provider declarations.
        string bootFile = Path.Combine(
            AppContext.BaseDirectory,
            "engine-assets",
            "options",
            "boot",
            "EngineBootDefault.toml"
            );

        if (!File.Exists(bootFile))
        {
            // ═══ If the file isn't present (isolated test run), skip gracefully.
            return;
        }

        string content = File.ReadAllText(bootFile);
        Assert.Contains(
            "Provider",
            content,
            StringComparison.OrdinalIgnoreCase
            );
        Assert.Contains(
            "GpuApi",
            content,
            StringComparison.OrdinalIgnoreCase
            );
        Assert.DoesNotContain(
            "Backend",
            content,
            StringComparison.OrdinalIgnoreCase
            );
    }

    [Fact]
    public void EngineConfig_DoesNotOwnGameSettings()
    {
        // ═══ Game-facing keys must not live in engine defaults; CyA owns its camera settings.
        string settingsFile = Path.Combine(
            AppContext.BaseDirectory,
            "engine-assets",
            "options",
            "settings",
            "EngineSettingsDefault.toml"
            );

        if (!File.Exists(settingsFile))
            return;

        string content = File.ReadAllText(settingsFile);
        Assert.DoesNotContain(
            "sensitivity",
            content,
            StringComparison.OrdinalIgnoreCase
            );
        Assert.DoesNotContain(
            "invert_x",
            content,
            StringComparison.OrdinalIgnoreCase
            );
        Assert.DoesNotContain(
            "chunk_distance",
            content,
            StringComparison.OrdinalIgnoreCase
            );
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // BOOT DIRECTORY
    // ════════════════════════════════════════════════════════════════════════════════
    // ═══ Excluded from runtime configuration.

    [Fact]
    public void BootFiles_AreNotLoadedIntoRuntimeConfiguration()
    {
        string engineRoot = Path.Combine(
            _testRoot,
            "engine",
            "options"
            );
        string gameRoot   = Path.Combine(
            _testRoot,
            "game",
            "options"
            );

        // ═══ A runtime config value and a boot value both live under the engine root.
        Write(Path.Combine(
            engineRoot,
            "config",
            "EngineConfigDefault.toml"
            ),
            "[Input]\nEnableKeyboard = true\n"
        );
        Write(Path.Combine(
            engineRoot,
            "boot",
            "EngineBootDefault.toml"
            ),
            "[Window]\nProvider = \"SilkNet\"\n[Graphics]\nGpuApi = \"Vulkan\"\n"
        );

        var module = new ConfigModule(new ConfigurationRoots(engineRoot, gameRoot));
        module.Build();
        module.Configure();

        Assert.True(module.Configuration.TryGet<IGameConfiguration>(out IGameConfiguration? cfg));

        // ═══ Runtime key from config/ must be present.
        Assert.True(cfg!.TryGet(
            "Input",
            "EnableKeyboard",
            out bool keyboard
            )
        );
        Assert.True(keyboard);

        // ═══ Bootstrap key from boot/ must NOT appear in the runtime configuration.
        Assert.False(cfg.TryGet(
            "Window",
            "Provider",
            out string? _
            ),
            "Bootstrap 'Window.Provider' must not bleed into runtime configuration."
        );
        Assert.False(cfg.TryGet(
            "Graphics",
            "GpuApi",
            out string? _
            ),
            "Bootstrap 'Graphics.GpuApi' must not bleed into runtime configuration."
        );
    }

    [Fact]
    public void GameBootFiles_AreNotLoadedIntoRuntimeConfiguration()
    {
        string engineRoot = Path.Combine(
            _testRoot,
            "engine",
            "options"
            );
        string gameRoot   = Path.Combine(
            _testRoot,
            "game",
            "options"
            );

        Write(Path.Combine(
            engineRoot,
            "config",
            "EngineConfigDefault.toml"
            ),
            "[Input]\nEnableKeyboard = true\n"
        );
        // ═══ Game-side boot override must also be excluded from runtime.
        Write(Path.Combine(
            gameRoot,
            "boot",
            "EngineBootOverride.toml"
            ),
            "[Graphics]\nGpuApi = \"OpenGL\"\n"
        );
        Write(Path.Combine(
            gameRoot,
            "settings",
            "GameSettings.toml"
            ),
            "[world]\nchunk_distance = 8\n"
        );

        var module = new ConfigModule(new ConfigurationRoots(engineRoot, gameRoot));
        module.Build();
        module.Configure();

        Assert.True(module.Configuration.TryGet<IGameConfiguration>(out IGameConfiguration? cfg));

        // ═══ Game-side runtime key must be present.
        Assert.True(cfg!.TryGet(
            "world",
            "chunk_distance",
            out long dist
            )
        );
        Assert.Equal(8L, dist);

        // ═══ Boot-only key must not be in runtime config.
        Assert.False(cfg.TryGet(
            "Graphics",
            "GpuApi",
            out string? _
            ),
            "Bootstrap 'Graphics.GpuApi' from game boot file must not appear in runtime config."
        );
    }

    [Fact]
    public void GameOwnedSettingsPersistToGameSettingsWithoutTouchingEngineOverrides()
    {
        string gameRoot = Path.Combine(
            _testRoot,
            "game",
            "options"
            );
        string gameSettingsPath = Path.Combine(
            gameRoot,
            "settings",
            "GameSettings.toml"
            );
        string engineOverridePath = Path.Combine(
            gameRoot,
            "settings",
            "EngineSettingsOverride.toml"
            );
        Write(gameSettingsPath, "[world]\nchunk_distance = 8\n[graphics]\nlegacy = true\n");
        Write(engineOverridePath, "[Window]\nMode = \"Windowed\"\n");

        var module = new ConfigModule(new ConfigurationRoots(null, gameRoot));
        module.Build();
        module.Configure();
        module.ConfigurationService.PersistGameSettings(new TestGameSettings(new Dictionary<string, object?>
        {
            ["graphics"] = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["mipmap_strength"] = 4,
                ["anisotropy"] = 16
            }
        }
        )
        );

        string persisted = File.ReadAllText(gameSettingsPath);
        Assert.Contains("chunk_distance = 8", persisted);
        Assert.Contains("legacy = true", persisted);
        Assert.Contains("mipmap_strength = 4", persisted);
        Assert.Contains("anisotropy = 16", persisted);
        Assert.Equal("[Window]\nMode = \"Windowed\"\n", File.ReadAllText(engineOverridePath));

        var reloaded = new ConfigModule(new ConfigurationRoots(null, gameRoot));
        reloaded.Build();
        reloaded.Configure();
        Assert.True(reloaded.Configuration.TryGet<IGameConfiguration>(out IGameConfiguration? configuration));
        Assert.True(configuration!.TryGet(
            "graphics",
            "mipmap_strength",
            out long mipmapStrength
            )
        );
        Assert.Equal(4L, mipmapStrength);
    }

    private static void Write(string path, string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
    }

    private sealed class TestGameSettings(IReadOnlyDictionary<string, object?> values) : IGameConfiguration
    {
        public IReadOnlyDictionary<string, object?> Values => values;

        public bool TryGet<T>(
            string section,
            string key,
            out T  value
            )
        {
            value = default!;
            if (values.TryGetValue(section, out object? sectionValue)
                && sectionValue is IReadOnlyDictionary<string, object?> table
                && table.TryGetValue(key, out object? raw)
                && raw is T typed)
            {
                value = typed;

                return true;
            }

            return false;
        }
    }
}
