using Xunit;

using TKingEngine.API.Core.Game;

using TKingEngine.Modules.Configuration;

namespace TKingEngine.Tests.Modules.Bootstrap;

/// <summary>
    ///     Verifies that <see cref="ConfigurationBootstrapLoader"/> correctly loads and merges
///     bootstrap TOML files from engine and game boot directories.
/// </summary>
public sealed class BootstrapConfigServiceTests : IDisposable
{
    private readonly string _root = Path.Combine(
        Path.GetTempPath(),
        "TKingEngine.BootstrapConfigServiceTests",
        Guid.NewGuid().ToString("N")
        );

    public BootstrapConfigServiceTests() => Directory.CreateDirectory(_root);

    public void Dispose()
    {
        if (Directory.Exists(_root))
            Directory.Delete(_root, recursive: true);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // NO BOOT DIRECTORIES
    // ════════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void NoBoot_ReturnsEmptyConfiguration()
    {
        IGameConfiguration config = ConfigurationBootstrapLoader.Load((string?)null, (string?)null);

        Assert.False(config.TryGet(
            "Window",
            "Provider",
            out string? _
            )
        );
        Assert.False(config.TryGet(
            "Graphics",
            "GpuApi",
            out string? _
            )
        );
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // ENGINE DEFAULTS ONLY
    // ════════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void EngineBootOnly_LoadsDefaults()
    {
        string engineBoot = Path.Combine(
            _root,
            "engine",
            "boot"
            );
        Write(Path.Combine(engineBoot, "EngineBootDefault.toml"),
            "[Window]\nProvider = \"SilkNet\"\n[Graphics]\nGpuApi = \"Vulkan\"\n"
        );

        IGameConfiguration config = ConfigurationBootstrapLoader.Load(engineBoot, null);

        Assert.True(config.TryGet(
            "Window",
            "Provider",
            out string? window
            )
        );
        Assert.Equal("SilkNet", window);
        Assert.True(config.TryGet(
            "Graphics",
            "GpuApi",
            out string? gpuApi
            )
        );
        Assert.Equal("Vulkan", gpuApi);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // GAME OVERRIDE
    // ════════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void GameOverride_ReplacesEngineDefault()
    {
        string engineBoot = Path.Combine(
            _root,
            "engine",
            "boot"
            );
        string gameBoot   = Path.Combine(
            _root,
            "game",
            "boot"
            );

        Write(Path.Combine(engineBoot, "EngineBootDefault.toml"),
            "[Window]\nProvider = \"SilkNet\"\n[Graphics]\nGpuApi = \"Vulkan\"\n"
        );
        Write(Path.Combine(gameBoot, "EngineBootOverride.toml"),
            "[Graphics]\nGpuApi = \"OpenGL\"\n"
        );

        IGameConfiguration config = ConfigurationBootstrapLoader.Load(engineBoot, gameBoot);

        // ═══ Game override wins for Graphics GPU API.
        Assert.True(config.TryGet(
            "Graphics",
            "GpuApi",
            out string? gpuApi
            )
        );
        Assert.Equal("OpenGL", gpuApi);
        // ═══ Engine default is preserved for Window.
        Assert.True(config.TryGet(
            "Window",
            "Provider",
            out string? window
            )
        );
        Assert.Equal("SilkNet", window);
    }

    [Fact]
    public void GameOverride_WithoutEngineRoot_LoadsGameOnly()
    {
        string gameBoot = Path.Combine(
            _root,
            "game",
            "boot"
            );
        Write(Path.Combine(gameBoot, "EngineBootOverride.toml"),
            "[Graphics]\nGpuApi = \"OpenGL\"\n"
        );

        IGameConfiguration config = ConfigurationBootstrapLoader.Load(null, gameBoot);

        Assert.True(config.TryGet(
            "Graphics",
            "GpuApi",
            out string? gpuApi
            )
        );
        Assert.Equal("OpenGL", gpuApi);
        // ═══ No Window provider was declared.
        Assert.False(config.TryGet(
            "Window",
            "Provider",
            out string? _
            )
        );
    }

    // ═══ MULTIPLE FILES — merge order.

    [Fact]
    public void MultipleEngineFiles_MergeAlphabetically()
    {
        string engineBoot = Path.Combine(
            _root,
            "engine",
            "boot"
            );
        // ═══ "a" comes before "b" alphabetically; "b" should win.
        Write(Path.Combine(engineBoot, "a_first.toml"), "[Graphics]\nGpuApi = \"OpenGL\"\n");
        Write(Path.Combine(engineBoot, "b_second.toml"), "[Graphics]\nGpuApi = \"Vulkan\"\n");

        IGameConfiguration config = ConfigurationBootstrapLoader.Load(engineBoot, null);

        Assert.True(config.TryGet(
            "Graphics",
            "GpuApi",
            out string? gpuApi
            )
        );
        Assert.Equal("Vulkan", gpuApi);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // MISSING OR EMPTY DIRECTORIES
    // ════════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void NonExistentBootRoot_ReturnsEmptyConfiguration()
    {
        string nonExistent = Path.Combine(
            _root,
            "doesnotexist",
            "boot"
            );

        IGameConfiguration config = ConfigurationBootstrapLoader.Load(nonExistent, null);

        Assert.False(config.TryGet(
            "Window",
            "Provider",
            out string? _
            )
        );
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // HELPERS
    // ════════════════════════════════════════════════════════════════════════════════

    private static void Write(string path, string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
    }
}
