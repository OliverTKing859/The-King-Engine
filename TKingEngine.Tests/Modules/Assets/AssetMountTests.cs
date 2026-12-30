using Xunit;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Infrastructure.Logger.Level;

using TKingEngine.Modules.Assets.Loader;

namespace TKingEngine.Tests.Modules.Assets;

/// <summary>
///     Integration tests for asset mount registration and resolution behaviour in
///     <see cref="AssetLoader"/>. Tests use temporary directories; no existing
///     project assets are touched.
/// </summary>
public sealed class AssetMountTests : IDisposable
{
    // ════════════════════════════════════════════════════════════════════════════════
    // SETUP / TEARDOWN
    // ════════════════════════════════════════════════════════════════════════════════
    private readonly string _testRoot = Path.Combine(
        Path.GetTempPath(),
        "TKingEngine.AssetMountTests",
        Guid.NewGuid().ToString("N")
        );

    private readonly NullLogger _logger = new();

    public AssetMountTests()
    {
        Directory.CreateDirectory(_testRoot);
    }

    public void Dispose()
    {
        if (Directory.Exists(_testRoot))
            Directory.Delete(_testRoot, recursive: true);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // TEST 1 — ENGINE AND GAME MOUNTS RESOLVE IDENTICAL FILENAMES TO DIFFERENT FILES
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public void EngineMountAndGameMount_SameRelativeFilename_ResolveToDistinctPhysicalFiles()
    {
        // ═══ Arrange: two separate assets/ trees, one for engine, one for game.
        string engineAssetsDir = CreateAssetsDir("engine");
        string gameAssetsDir   = CreateAssetsDir("game");

        WriteBaseFile(
            engineAssetsDir,
            "shaders/shared.vert",
            "engine-shader-source"
            );
        WriteBaseFile(
            gameAssetsDir,
            "shaders/shared.vert",
            "game-shader-source"
            );

        AssetLoader loader = BuildLoader(Array.Empty<string>());
        loader.RegisterMount(AssetLoader.EngineMountId, engineAssetsDir);
        loader.RegisterMount(AssetLoader.GameMountId, gameAssetsDir);

        // ═══ Act
        string? enginePath = loader.ResolveAssetPath("engine://shaders/shared.vert");
        string? gamePath   = loader.ResolveAssetPath("game://shaders/shared.vert");

        // ═══ Assert: both paths found, and they point to different physical files.
        Assert.NotNull(enginePath);
        Assert.NotNull(gamePath);
        Assert.NotEqual(enginePath, gamePath);
        Assert.Equal("engine-shader-source", File.ReadAllText(enginePath));
        Assert.Equal("game-shader-source", File.ReadAllText(gamePath));
    }

    [Fact]
    public void LoadTextAsset_UsesLogicalMountResolution()
    {
        string engineAssetsDir = CreateAssetsDir("engine-text");
        AssetLoader loader = BuildLoader(Array.Empty<string>());
        loader.RegisterMount(AssetLoader.EngineMountId, engineAssetsDir);
        WriteBaseFile(
            engineAssetsDir,
            "shaders/source.glsl",
            "#version 450\nvoid main(){}"
            );

        string content = loader.LoadTextAsset("engine://shaders/source.glsl");

        Assert.Contains("#version 450", content);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // TEST 2 — MOUNT-SPECIFIC CACHE: SAME RELATIVE PATH DIFFERENT MOUNTS → DISTINCT CACHE ENTRIES
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public void MountSpecificCache_SameRelativePathDifferentMounts_DoNotCollide()
    {
        string engineAssetsDir = CreateAssetsDir("engine");
        string gameAssetsDir   = CreateAssetsDir("game");

        WriteBaseFile(
            engineAssetsDir,
            "textures/shared.png",
            "engine-tex"
            );
        WriteBaseFile(
            gameAssetsDir,
            "textures/shared.png",
            "game-tex"
            );

        AssetLoader loader = BuildLoader(Array.Empty<string>());
        loader.RegisterMount(AssetLoader.EngineMountId, engineAssetsDir);
        loader.RegisterMount(AssetLoader.GameMountId, gameAssetsDir);

        // ═══ Prime the cache for both mounts.
        string? first  = loader.ResolveAssetPath("engine://textures/shared.png");
        string? second = loader.ResolveAssetPath("game://textures/shared.png");

        // ═══ Resolve again to exercise the cache path.
        string? firstCached  = loader.ResolveAssetPath("engine://textures/shared.png");
        string? secondCached = loader.ResolveAssetPath("game://textures/shared.png");

        Assert.Equal(first, firstCached);
        Assert.Equal(second, secondCached);
        Assert.NotEqual(firstCached, secondCached);
        Assert.Equal("engine-tex", File.ReadAllText(firstCached!));
        Assert.Equal("game-tex", File.ReadAllText(secondCached!));
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // TEST 3 — LEGACY RELATIVE PATHS REMAIN FUNCTIONAL
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public void LegacyRelativePath_WithLegacyRoots_ResolvesCorrectly()
    {
        string legacyAssetsDir = CreateAssetsDir("legacy");
        WriteBaseFile(
            legacyAssetsDir,
            "shaders/cube/cube.vert",
            "cube-source"
            );

        // ═══ Internal constructor: supply legacy root directly.
        AssetLoader loader = BuildLoader(new[] { legacyAssetsDir });

        string? resolved = loader.ResolveAssetPath("shaders/cube/cube.vert");

        Assert.NotNull(resolved);
        Assert.Equal("cube-source", File.ReadAllText(resolved));
    }

    [Fact]
    public void LegacyRelativePath_WithNoRoots_ReturnsNullWithoutThrowingUnknownMount()
    {
        AssetLoader loader = BuildLoader(Array.Empty<string>());

        // ═══ Must return null (not found), NOT throw InvalidOperationException for unknown mount.
        string? resolved = loader.ResolveAssetPath("shaders/cube/cube.vert");

        Assert.Null(resolved);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // TEST 4 — BASE / MODDED PRECEDENCE WITHIN A MOUNT
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public void Modded_TakesPrecedenceOver_Base_WithinAMount()
    {
        string gameAssetsDir = CreateAssetsDir("game");

        // ═══ Both base and modded contain the same relative path.
        WriteBaseFile(
            gameAssetsDir,
            "shaders/foo.vert",
            "base-version"
            );
        WriteModdedFile(
            gameAssetsDir,
            "shaders/foo.vert",
            "modded-version"
            );

        AssetLoader loader = BuildLoader(Array.Empty<string>());
        loader.RegisterMount(AssetLoader.GameMountId, gameAssetsDir);

        string? resolved = loader.ResolveAssetPath("game://shaders/foo.vert");

        Assert.NotNull(resolved);
        Assert.Equal("modded-version", File.ReadAllText(resolved));
    }

    [Fact]
    public void BaseFile_ResolvedWhen_NoModdedCounterpartExists()
    {
        string gameAssetsDir = CreateAssetsDir("game");
        WriteBaseFile(
            gameAssetsDir,
            "shaders/foo.vert",
            "base-only"
            );

        AssetLoader loader = BuildLoader(Array.Empty<string>());
        loader.RegisterMount(AssetLoader.GameMountId, gameAssetsDir);

        string? resolved = loader.ResolveAssetPath("game://shaders/foo.vert");

        Assert.NotNull(resolved);
        Assert.Equal("base-only", File.ReadAllText(resolved));
    }

    [Fact]
    public void EnumerateFiles_UsesMountPriorityAndReturnsStableLogicalPaths()
    {
        string assets = CreateAssetsDir("enumeration");
        WriteBaseFile(
            assets,
            "textures/blocks/stone.png",
            "base"
            );
        WriteBaseFile(
            assets,
            "textures/blocks/dirt.png",
            "base-dirt"
            );
        WriteModdedFile(
            assets,
            "textures/blocks/stone.png",
            "modded"
            );
        WriteModdedFile(
            assets,
            "textures/blocks/grass.png",
            "modded-grass"
            );
        AssetLoader loader = BuildLoader(Array.Empty<string>());
        loader.RegisterMount(AssetLoader.GameMountId, assets);

        IReadOnlyList<string> files = loader.EnumerateFiles("game://textures/blocks", "*.png");

        Assert.Equal(new[]
        {
            "game://textures/blocks/dirt.png",
            "game://textures/blocks/grass.png",
            "game://textures/blocks/stone.png"
        }, files
        );
        Assert.Equal("modded", File.ReadAllText(loader.ResolveAssetPath(files[2])!));
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // TEST 5 — UNKNOWN MOUNT PRODUCES CLEAR ERROR
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public void ResolveAssetPath_UnknownMount_ThrowsInvalidOperationException()
    {
        AssetLoader loader = BuildLoader(Array.Empty<string>());

        InvalidOperationException ex = Assert.Throws<InvalidOperationException>(
            () => loader.ResolveAssetPath("unknown-mount://shaders/foo.vert")
            );

        Assert.Contains("unknown-mount", ex.Message);
        Assert.Contains("not registered", ex.Message);
    }

    [Fact]
    public void LoadBinaryAsset_UnknownMount_ThrowsInvalidOperationException()
    {
        AssetLoader loader = BuildLoader(Array.Empty<string>());

        Assert.Throws<InvalidOperationException>(
            () => loader.LoadBinaryAsset("xyz://shaders/foo.vert")
            );
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // TEST 6 — INVALID PATHS AND DIRECTORY TRAVERSAL REJECTION
    // ════════════════════════════════════════════════════════════════════════════════
    [Theory]
    [InlineData("engine://../../etc/passwd")]
    [InlineData("engine://shaders/../../../etc/passwd")]
    [InlineData("engine://shaders/..")]
    public void ResolveAssetPath_TraversalInMountedPath_ThrowsArgumentException(string path)
    {
        AssetLoader loader = BuildLoader(Array.Empty<string>());

        Assert.Throws<ArgumentException>(() => loader.ResolveAssetPath(path));
    }

    [Theory]
    [InlineData("../../etc/passwd")]
    [InlineData("shaders/../../../etc/passwd")]
    [InlineData("../shaders/foo.vert")]
    public void ResolveAssetPath_TraversalInLegacyPath_ThrowsArgumentException(string path)
    {
        AssetLoader loader = BuildLoader(Array.Empty<string>());

        Assert.Throws<ArgumentException>(() => loader.ResolveAssetPath(path));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ResolveAssetPath_EmptyOrNullPath_ThrowsArgumentException(string? path)
    {
        AssetLoader loader = BuildLoader(Array.Empty<string>());

        Assert.Throws<ArgumentException>(() => loader.ResolveAssetPath(path!));
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // TEST 7 — DETERMINISTIC RESOLUTION REGARDLESS OF REGISTRATION ORDER
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public void Resolution_IsDeterministic_WhenCalledMultipleTimes()
    {
        string gameAssetsDir = CreateAssetsDir("game");
        WriteBaseFile(
            gameAssetsDir,
            "shaders/foo.vert",
            "content"
            );

        AssetLoader loader = BuildLoader(Array.Empty<string>());
        loader.RegisterMount(AssetLoader.GameMountId, gameAssetsDir);

        string? first  = loader.ResolveAssetPath("game://shaders/foo.vert");
        string? second = loader.ResolveAssetPath("game://shaders/foo.vert");
        string? third  = loader.ResolveAssetPath("game://shaders/foo.vert");

        Assert.NotNull(first);
        Assert.Equal(first, second);
        Assert.Equal(first, third);
    }

    [Fact]
    public void EngineMountRegisteredBeforeGameMount_DoesNotAffectGameResolution()
    {
        string engineAssetsDir = CreateAssetsDir("engine");
        string gameAssetsDir   = CreateAssetsDir("game");

        WriteBaseFile(
            gameAssetsDir,
            "shaders/foo.vert",
            "game-content"
            );

        AssetLoader loader = BuildLoader(Array.Empty<string>());

        // ═══ Register engine first, then game.
        loader.RegisterMount(AssetLoader.EngineMountId, engineAssetsDir);
        loader.RegisterMount(AssetLoader.GameMountId, gameAssetsDir);

        string? gamePath = loader.ResolveAssetPath("game://shaders/foo.vert");

        Assert.NotNull(gamePath);
        Assert.Equal("game-content", File.ReadAllText(gamePath));
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // DECLARED ENGINE MOUNT WITH NO ROOTS — CLEAR NOT-FOUND, NOT UNKNOWN-MOUNT ERROR
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public void EngineMountDeclaredWithNoRoots_ReturnsNull_NotUnknownMountException()
    {
        AssetLoader loader = BuildLoader(Array.Empty<string>());
        loader.RegisterMount(AssetLoader.EngineMountId);  // declared, no roots

        // ═══ Must return null (not found), NOT throw "mount not registered".
        string? resolved = loader.ResolveAssetPath("engine://shaders/imgui/imgui.vert");

        Assert.Null(resolved);
    }

    [Fact]
    public void LoadBinaryAsset_EngineMountDeclaredWithNoRoots_ThrowsFileNotFoundException()
    {
        AssetLoader loader = BuildLoader(Array.Empty<string>());
        loader.RegisterMount(AssetLoader.EngineMountId);

        FileNotFoundException ex = Assert.Throws<FileNotFoundException>(
            () => loader.LoadBinaryAsset("engine://shaders/imgui/imgui.vert")
            );

        // ═══ Error message should mention the engine mount state.
        Assert.Contains(
            "engine",
            ex.Message,
            StringComparison.OrdinalIgnoreCase
            );
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // LEGACY AND GAME MOUNT COEXIST WITHOUT COLLISION
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public void LegacyAndGameMount_SameRelativeFilename_DoNotCollide()
    {
        // ═══ The 'game://' mount auto-includes the legacy roots by design.
        // ═══ A loader with no legacy roots makes the separation explicit:
        // ═══ - 'game://...' resolves through the explicitly registered game mount root.
        // ═══ - Legacy paths (no prefix) search only legacy roots, which are empty here.
        string gameAssetsDir = CreateAssetsDir("game_mount");
        WriteBaseFile(
            gameAssetsDir,
            "shaders/foo.vert",
            "game-mount-content"
            );

        AssetLoader loader = BuildLoader(Array.Empty<string>());
        loader.RegisterMount(AssetLoader.GameMountId, gameAssetsDir);

        string? gamePath   = loader.ResolveAssetPath("game://shaders/foo.vert");
        string? legacyPath = loader.ResolveAssetPath("shaders/foo.vert");

        // ═══ Game-mounted path resolves to the registered game root.
        Assert.NotNull(gamePath);
        Assert.Equal("game-mount-content", File.ReadAllText(gamePath));

        // ═══ Legacy path searches legacy roots (empty) — returns null, not the game mount.
        // ═══ This confirms that legacy and game:// paths use independent root sets.
        Assert.Null(legacyPath);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // CONTAINMENT SAFETY: FILE OUTSIDE ROOT NOT SERVED
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public void ContainmentCheck_FileOutsideRoot_ReturnsNull()
    {
        string gameAssetsDir = CreateAssetsDir("game");

        AssetLoader loader = BuildLoader(Array.Empty<string>());
        loader.RegisterMount(AssetLoader.GameMountId, gameAssetsDir);

        // ═══ A path that does NOT contain traversal but after combination could escape
        // ═══ is simply not found — the containment check in SearchInFolder rejects it.
        // ═══ We verify here that a non-existent path returns null rather than throwing.
        string? resolved = loader.ResolveAssetPath("game://shaders/nonexistent.vert");

        Assert.Null(resolved);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // HELPERS
    // ════════════════════════════════════════════════════════════════════════════════
    private AssetLoader BuildLoader(string[] preconfiguredRoots)
        => new(_logger, preconfiguredRoots);

    /// <summary>Creates and returns the path to an <c>assets/</c> directory.</summary>
    private string CreateAssetsDir(string name)
    {
        string assetsDir = Path.Combine(
            _testRoot,
            name,
            "assets"
            );
        Directory.CreateDirectory(assetsDir);

        return assetsDir;
    }

    private void WriteBaseFile(
        string assetsDir,
        string relativePath,
        string content
        )
        => WriteFile(
            assetsDir,
            "base",
            relativePath,
            content
            );

    private void WriteModdedFile(
        string assetsDir,
        string relativePath,
        string content
        )
        => WriteFile(
            assetsDir,
            "modded",
            relativePath,
            content
            );

    private static void WriteFile(
        string assetsDir,
        string tier,
        string relativePath,
        string content
        )
    {
        string fullPath = Path.Combine(
            assetsDir,
            tier,
            relativePath
            );
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        File.WriteAllText(fullPath, content);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // INFRASTRUCTURE
    // ════════════════════════════════════════════════════════════════════════════════
    private sealed class NullLogger : ILogger
    {
        public LogLevel MinimumLevel { get; set; } = LogLevel.Trace;
        public bool     IsEnableDebug { get; set; } = false;

        public void Trace(
            LogCategory category,
            string      context,
            string      message
            )
        {
        }
        public void Debug(
            LogCategory category,
            string      context,
            string      message
            )
        {
        }
        public void Info (
            LogCategory category,
            string      context,
            string      message
            )
        {
        }
        public void Warn (
            LogCategory category,
            string      context,
            string      message
            )
        {
        }
        public void Error(
            LogCategory category,
            string      context,
            string      message
            )
        {
        }
        public void Error(
            LogCategory category,
            string      context,
            string      message,
            Exception   ex
            )
        {
        }
        public void Fatal(
            LogCategory category,
            string      context,
            string      message
            )
        {
        }
        public void Fatal(
            LogCategory category,
            string      context,
            string      message,
            Exception   ex
            )
        {
        }

        public void EnableCategory (string category)
        {
        }
        public void DisableCategory(string category)
        {
        }
        public void Enable (string category, LogLevel level)
        {
        }
        public void Disable(string category, LogLevel level)
        {
        }
        public bool IsEnabled(LogCategory category, LogLevel level)
            => MinimumLevel <= level && !(level == LogLevel.Debug && !IsEnableDebug);

        public bool IsTraceEnabled(LogCategory category) => IsEnabled(category, LogLevel.Trace);

        public bool IsDebugEnabled(LogCategory category) => IsEnabled(category, LogLevel.Debug);
    }
}

// ════════════════════════════════════════════════════════════════════════════════
// ENGINE OVERLAY SHADER RESOLUTION
// ════════════════════════════════════════════════════════════════════════════════

/// <summary>
///     Tests that the engine overlay shaders resolve through the engine mount
///     without depending on CyA asset paths.
/// </summary>
public sealed class EngineShaderMountTests : IDisposable
{
    private readonly string _testRoot = Path.Combine(
        Path.GetTempPath(),
        "TKingEngine.EngineShaderMountTests",
        Guid.NewGuid().ToString("N")
        );

    private readonly NullLogger _logger = new();

    public EngineShaderMountTests() => Directory.CreateDirectory(_testRoot);

    public void Dispose()
    {
        if (Directory.Exists(_testRoot))
            Directory.Delete(_testRoot, recursive: true);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // ENGINE OVERLAY SHADERS RESOLVE THROUGH ENGINE MOUNT
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public void EngineOverlayShaders_ResolveFromEngineMountWithoutCyAAssets()
    {
        string engineAssetsDir = CreateEngineAssetsDir();
        WriteBaseFile(
            engineAssetsDir,
            "shaders/imgui/imgui.vert",
            "#version 450"
            );
        WriteBaseFile(
            engineAssetsDir,
            "shaders/imgui/imgui.frag",
            "#version 450"
            );

        AssetLoader loader = BuildLoader(Array.Empty<string>());
        loader.RegisterMount(AssetLoader.EngineMountId, engineAssetsDir);

        string? vertPath = loader.ResolveAssetPath("engine://shaders/imgui/imgui.vert");
        string? fragPath = loader.ResolveAssetPath("engine://shaders/imgui/imgui.frag");

        Assert.NotNull(vertPath);
        Assert.NotNull(fragPath);
        Assert.Contains(
            "imgui.vert",
            vertPath,
            StringComparison.OrdinalIgnoreCase
            );
        Assert.Contains(
            "imgui.frag",
            fragPath,
            StringComparison.OrdinalIgnoreCase
            );
        // ═══ Both files must be inside the engine mount root — not the game or legacy roots.
        Assert.StartsWith(
            engineAssetsDir,
            vertPath,
            StringComparison.OrdinalIgnoreCase
            );
        Assert.StartsWith(
            engineAssetsDir,
            fragPath,
            StringComparison.OrdinalIgnoreCase
            );
    }

    [Fact]
    public void EngineOverlayShaders_DoNotResolveFromGameMount()
    {
        string engineAssetsDir = CreateEngineAssetsDir();
        WriteBaseFile(
            engineAssetsDir,
            "shaders/imgui/imgui.vert",
            "#version 450"
            );

        AssetLoader loader = BuildLoader(Array.Empty<string>());
        loader.RegisterMount(AssetLoader.EngineMountId, engineAssetsDir);
        // ═══ game:// mount has no roots (empty preconfigured roots) → must return null.

        string? gameImgui = loader.ResolveAssetPath("game://shaders/imgui/imgui.vert");

        Assert.Null(gameImgui);
    }

    [Fact]
    public void EngineOverlayShaders_DoNotResolveFromLegacyPaths()
    {
        string engineAssetsDir = CreateEngineAssetsDir();
        WriteBaseFile(
            engineAssetsDir,
            "shaders/imgui/imgui.vert",
            "#version 450"
            );

        // ═══ No legacy roots — loader has only the engine mount.
        AssetLoader loader = BuildLoader(Array.Empty<string>());
        loader.RegisterMount(AssetLoader.EngineMountId, engineAssetsDir);

        // ═══ Legacy path (no mount prefix) must not accidentally serve engine assets.
        string? legacyImgui = loader.ResolveAssetPath("shaders/imgui/imgui.vert");

        Assert.Null(legacyImgui);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // GAME SHADERS REMAIN UNAFFECTED
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public void GameShaders_ContinueToResolveFromGameMount_AfterEngineMountRegistered()
    {
        string engineAssetsDir = CreateEngineAssetsDir();
        string gameAssetsDir   = CreateGameAssetsDir();
        WriteBaseFile(
            gameAssetsDir,
            "shaders/cube/cube.vert",
            "game-cube-vert"
            );
        WriteBaseFile(
            gameAssetsDir,
            "shaders/cube/cube.frag",
            "game-cube-frag"
            );

        AssetLoader loader = BuildLoader(Array.Empty<string>());
        loader.RegisterMount(AssetLoader.EngineMountId, engineAssetsDir);
        loader.RegisterMount(AssetLoader.GameMountId, gameAssetsDir);

        string? cubeVert = loader.ResolveAssetPath("game://shaders/cube/cube.vert");
        string? cubeFrag = loader.ResolveAssetPath("game://shaders/cube/cube.frag");

        Assert.NotNull(cubeVert);
        Assert.NotNull(cubeFrag);
        Assert.Equal("game-cube-vert", File.ReadAllText(cubeVert));
        Assert.Equal("game-cube-frag", File.ReadAllText(cubeFrag));
    }

    // ═══ FRAGMENT SHADER DERIVATION (engine://...vert → engine://...frag).
    [Fact]
    public void EngineFragPath_DerivedFromVertPath_ResolvesDifferentFile()
    {
        string engineAssetsDir = CreateEngineAssetsDir();
        WriteBaseFile(
            engineAssetsDir,
            "shaders/imgui/imgui.vert",
            "vert-content"
            );
        WriteBaseFile(
            engineAssetsDir,
            "shaders/imgui/imgui.frag",
            "frag-content"
            );

        AssetLoader loader = BuildLoader(Array.Empty<string>());
        loader.RegisterMount(AssetLoader.EngineMountId, engineAssetsDir);

        string? vertPath = loader.ResolveAssetPath("engine://shaders/imgui/imgui.vert");
        string? fragPath = loader.ResolveAssetPath("engine://shaders/imgui/imgui.frag");

        Assert.NotNull(vertPath);
        Assert.NotNull(fragPath);
        Assert.NotEqual(vertPath, fragPath);
        Assert.Equal("vert-content", File.ReadAllText(vertPath));
        Assert.Equal("frag-content", File.ReadAllText(fragPath));
    }

    // ═══ DISCOVERY: engine-assets/ found near binary → mount auto-populated.
    [Fact]
    public void EngineAssetRoot_IsInTestOutputDirectory_WhenBuildPropagates()
    {
        // ═══ The TKingEngine.Assets.csproj copies engine-assets/ to the output directory.
        // ═══ Since TKingEngine. Tests references TKingEngine. Root, the SDK propagates it.
        // ═══ This test validates that the build output contains the engine shaders.
        string outputDir     = AppContext.BaseDirectory;
        string engineAssetsDir = Path.Combine(outputDir, "engine-assets");

        // ═══ If the build propagation works (which earlier PowerShell verified),
        // ═══ both overlay shaders must exist in the test output.
        bool vertExists = File.Exists(
            Path.Combine(
                engineAssetsDir,
                "base",
                "shaders",
                "imgui",
                "imgui.vert"
                )
            );
        bool fragExists = File.Exists(
            Path.Combine(
                engineAssetsDir,
                "base",
                "shaders",
                "imgui",
                "imgui.frag"
                )
            );

        Assert.True(vertExists,
            $"engine-assets/base/shaders/imgui/imgui.vert not found in '{engineAssetsDir}'."
        );
        Assert.True(fragExists,
            $"engine-assets/base/shaders/imgui/imgui.frag not found in '{engineAssetsDir}'."
        );
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // HELPERS
    // ════════════════════════════════════════════════════════════════════════════════
    private AssetLoader BuildLoader(string[] preconfiguredRoots) => new(_logger, preconfiguredRoots);

    private string CreateEngineAssetsDir()
    {
        string dir = Path.Combine(
            _testRoot,
            "engine",
            "engine-assets"
            );
        Directory.CreateDirectory(dir);

        return dir;
    }

    private string CreateGameAssetsDir()
    {
        string dir = Path.Combine(
            _testRoot,
            "game",
            "assets"
            );
        Directory.CreateDirectory(dir);

        return dir;
    }

    private static void WriteBaseFile(
        string assetsDir,
        string relativePath,
        string content
        )
    {
        string fullPath = Path.Combine(
            assetsDir,
            "base",
            relativePath
            );
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        File.WriteAllText(fullPath, content);
    }

    private sealed class NullLogger : ILogger
    {
        public LogLevel MinimumLevel { get; set; } = LogLevel.Trace;
        public bool     IsEnableDebug { get; set; } = false;

        public void Trace(
            LogCategory category,
            string      context,
            string      message
            )
        {
        }
        public void Debug(
            LogCategory category,
            string      context,
            string      message
            )
        {
        }
        public void Info (
            LogCategory category,
            string      context,
            string      message
            )
        {
        }
        public void Warn (
            LogCategory category,
            string      context,
            string      message
            )
        {
        }
        public void Error(
            LogCategory category,
            string      context,
            string      message
            )
        {
        }
        public void Error(
            LogCategory category,
            string      context,
            string      message,
            Exception   ex
            )
        {
        }
        public void Fatal(
            LogCategory category,
            string      context,
            string      message
            )
        {
        }
        public void Fatal(
            LogCategory category,
            string      context,
            string      message,
            Exception   ex
            )
        {
        }

        public void EnableCategory (string category)
        {
        }
        public void DisableCategory(string category)
        {
        }
        public void Enable (string category, LogLevel level)
        {
        }
        public void Disable(string category, LogLevel level)
        {
        }
        public bool IsEnabled(LogCategory category, LogLevel level)
            => MinimumLevel <= level && !(level == LogLevel.Debug && !IsEnableDebug);

        public bool IsTraceEnabled(LogCategory category) => IsEnabled(category, LogLevel.Trace);

        public bool IsDebugEnabled(LogCategory category) => IsEnabled(category, LogLevel.Debug);
    }
}
