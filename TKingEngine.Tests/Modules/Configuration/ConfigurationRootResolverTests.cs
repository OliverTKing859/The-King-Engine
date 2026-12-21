using TKingEngine.Modules.Configuration;

using Xunit;

namespace TKingEngine.Tests.Modules.Configuration;

/// <summary>
///     Verifies automatic configuration folder discovery without relying on the developer's
///     real repository layout. Every scenario uses a temporary directory tree and injected
///     probe paths.
/// </summary>
public sealed class ConfigurationRootResolverTests : IDisposable
{
    private readonly string _testRoot = Path.Combine(
        Path.GetTempPath(),
        "TKingEngine.ConfigurationRootResolverTests",
        Guid.NewGuid().ToString("N"));

    public ConfigurationRootResolverTests() => Directory.CreateDirectory(_testRoot);

    public void Dispose()
    {
        if (Directory.Exists(_testRoot))
            Directory.Delete(_testRoot, recursive: true);
    }

    // ═══ â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    // ═══ DEVELOPMENT LAYOUT â€” separate engine and game project folders
    // ═══ â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•

    [Fact]
    public void DevelopmentLayout_ResolvesEngineAssetRoot_AndGameProjectRoot()
    {
        string gameProject = Path.Combine(_testRoot, "Game");
        string binary      = Path.Combine(gameProject, "bin", "Debug", "net10.0");

        Write(Path.Combine(gameProject, "Game.csproj"), "<Project/>");
        Write(Path.Combine(gameProject, "options", "settings", "GameSettings.toml"), "[world]\nchunk_distance = 8\n");
        Write(Path.Combine(binary, "engine-assets", "options", "config", "EngineConfigDefault.toml"), "[Window]\nBackend = \"SilkNet\"\n");
        Write(Path.Combine(binary, "options", "settings", "GameSettings.toml"), "[world]\nchunk_distance = 8\n");

        ConfigurationRoots roots = new ConfigurationRootResolver([binary]).Resolve();

        Assert.Equal(Path.Combine(binary, "engine-assets", "options"), roots.EngineConfigurationRoot);
        Assert.Equal(Path.Combine(gameProject, "options"), roots.GameConfigurationRoot);
        Assert.False(roots.IsSharedRoot);
    }

    // ═══ â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    // ═══ DEPLOYMENT LAYOUT â€” no project markers present
    // ═══ â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•

    [Fact]
    public void DeploymentLayout_ResolvesSeparatedFolders_WithoutProjectMarkers()
    {
        string binary = Path.Combine(_testRoot, "publish");

        Write(Path.Combine(binary, "engine-assets", "options", "settings", "EngineConfigDefault.toml"), "[Window]\nWidth = 1920\n");
        Write(Path.Combine(binary, "options", "settings", "GameSettings.toml"), "[world]\nchunk_distance = 12\n");

        ConfigurationRoots roots = new ConfigurationRootResolver([binary]).Resolve();

        Assert.Equal(Path.Combine(binary, "engine-assets", "options"), roots.EngineConfigurationRoot);
        Assert.Equal(Path.Combine(binary, "options"), roots.GameConfigurationRoot);
        Assert.False(roots.IsSharedRoot);
    }

    // ═══ â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    // ═══ LEGACY LAYOUT â€” both configuration kinds share one folder
    // ═══ â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•

    [Fact]
    public void LegacySharedFolder_IsReportedAsSharedRoot()
    {
        string binary = Path.Combine(_testRoot, "legacy");

        Write(Path.Combine(binary, "options", "config", "EngineConfigDefault.toml"), "[Window]\nBackend = \"SilkNet\"\n");
        Write(Path.Combine(binary, "options", "settings", "GameSettings.toml"), "[world]\nchunk_distance = 16\n");

        ConfigurationRoots roots = new ConfigurationRootResolver([binary]).Resolve();

        Assert.Equal(Path.Combine(binary, "options"), roots.EngineConfigurationRoot);
        Assert.Equal(Path.Combine(binary, "options"), roots.GameConfigurationRoot);
        Assert.True(roots.IsSharedRoot);
    }

    // ═══ â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    // ═══ NEAREST VALID MATCH â€” distant parent folders are ignored
    // ═══ â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•

    [Fact]
    public void MultipleParentOptionsFolders_PrefersNearestGameProject()
    {
        string gameProject = Path.Combine(_testRoot, "Game");
        string binary      = Path.Combine(gameProject, "bin");

        Write(Path.Combine(_testRoot, "options", "settings", "GameSettings.toml"), "[world]\nchunk_distance = 1\n");
        Write(Path.Combine(gameProject, "Game.csproj"), "<Project/>");
        Write(Path.Combine(gameProject, "options", "settings", "GameSettings.toml"), "[world]\nchunk_distance = 16\n");
        Write(Path.Combine(binary, "engine-assets", "options", "config", "EngineConfigDefault.toml"), "[Window]\nWidth = 1280\n");

        ConfigurationRoots roots = new ConfigurationRootResolver([binary]).Resolve();

        Assert.Equal(Path.Combine(gameProject, "options"), roots.GameConfigurationRoot);
        Assert.Equal(Path.Combine(binary, "engine-assets", "options"), roots.EngineConfigurationRoot);
    }

    // ═══ â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    // ═══ OPTIONAL GAME CONFIGURATION â€” must not fail startup
    // ═══ â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•

    [Fact]
    public void MissingGameConfiguration_YieldsNoGameRoot_WithoutThrowing()
    {
        string binary = Path.Combine(_testRoot, "nogame");
        Write(Path.Combine(binary, "engine-assets", "options", "config", "EngineConfigDefault.toml"), "[Window]\nWidth = 1280\n");

        ConfigurationRoots roots = new ConfigurationRootResolver([binary]).Resolve();

        Assert.Equal(Path.Combine(binary, "engine-assets", "options"), roots.EngineConfigurationRoot);
        Assert.Null(roots.GameConfigurationRoot);
    }

    [Fact]
    public void MissingEngineConfiguration_YieldsNoEngineRoot_WithoutThrowing()
    {
        string gameProject = Path.Combine(_testRoot, "Game");
        Write(Path.Combine(gameProject, "Game.csproj"), "<Project/>");
        Write(Path.Combine(gameProject, "options", "settings", "GameSettings.toml"), "[world]\nchunk_distance = 4\n");

        ConfigurationRoots roots = new ConfigurationRootResolver([gameProject]).Resolve();

        Assert.Null(roots.EngineConfigurationRoot);
        Assert.Equal(Path.Combine(gameProject, "options"), roots.GameConfigurationRoot);
    }

    // ═══ â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    // ═══ AMBIGUITY â€” equally ranked game folders must be reported
    // ═══ â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•

    [Fact]
    public void AmbiguousGameFolders_ThrowsWithInvestigatedPaths()
    {
        string first  = Path.Combine(_testRoot, "Alpha");
        string second = Path.Combine(_testRoot, "Beta");

        Write(Path.Combine(first, "Alpha.csproj"), "<Project/>");
        Write(Path.Combine(first, "options", "settings", "GameSettings.toml"), "[world]\nchunk_distance = 1\n");
        Write(Path.Combine(second, "Beta.csproj"), "<Project/>");
        Write(Path.Combine(second, "options", "settings", "GameSettings.toml"), "[world]\nchunk_distance = 2\n");

        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
            () => new ConfigurationRootResolver([
                Path.Combine(first, "options"),
                Path.Combine(second, "options")]).Resolve());

        Assert.Contains("ambiguous", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(Path.Combine(first, "options"), exception.Message, StringComparison.Ordinal);
        Assert.Contains(Path.Combine(second, "options"), exception.Message, StringComparison.Ordinal);
    }

    // ═══ â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    // ═══ CONTENT CLASSIFICATION
    // ═══ â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•

    [Fact]
    public void EngineAssetFolder_IsNeverClaimedAsGameRoot()
    {
        string binary = Path.Combine(_testRoot, "onlyengine");
        Write(Path.Combine(binary, "engine-assets", "options", "settings", "EngineConfigDefault.toml"), "[Window]\nWidth = 1920\n");

        ConfigurationRoots roots = new ConfigurationRootResolver([binary]).Resolve();

        Assert.Equal(Path.Combine(binary, "engine-assets", "options"), roots.EngineConfigurationRoot);
        Assert.Null(roots.GameConfigurationRoot);
    }

    [Fact]
    public void LegacyConfigFolderName_IsAcceptedForGameConfiguration()
    {
        string gameProject = Path.Combine(_testRoot, "Game");
        Write(Path.Combine(gameProject, "Game.csproj"), "<Project/>");
        Write(Path.Combine(gameProject, "Config", "Settings", "GameSettings.toml"), "[world]\nchunk_distance = 6\n");

        ConfigurationRoots roots = new ConfigurationRootResolver([gameProject]).Resolve();

        Assert.Equal(Path.Combine(gameProject, "Config"), roots.GameConfigurationRoot);
    }

    private static void Write(string path, string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
    }
}

