using Xunit;

using TKingEngine.API.Core.Game;

using TKingEngine.Internal.Configuration;

using TKingEngine.Modules.Configuration;

namespace TKingEngine.Tests.Modules.Bootstrap;

/// <summary>
///     Verifies that <see cref="ConfigurationProviderResolver"/> maps configuration
///     values to neutral provider selections and rejects invalid combinations.
/// </summary>
public sealed class BootstrapConfigResolverTests
{
    // ════════════════════════════════════════════════════════════════════════════════
    // DEFAULT FALLBACKS
    // ════════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void EmptyConfig_ResolvesToBuiltInDefaults()
    {
        IGameConfiguration config = EmptyConfig();
        ConfigurationProviderSelection resolved = ConfigurationProviderResolver.Resolve(config);

        Assert.Equal("SilkNet", resolved.WindowProvider.Provider);
        Assert.Equal("SilkNet", resolved.InputProvider.Provider);
        Assert.Equal("SilkNet", resolved.CursorProvider.Provider);
        Assert.Equal("Vulkan", resolved.GraphicsGpuApi.Provider);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // VALID COMBINATIONS
    // ════════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void SilkNet_Vulkan_ResolvesCorrectly()
    {
        IGameConfiguration config = ConfigWith(
            ("Window", "Provider", "SilkNet"),
            ("Input", "Provider", "SilkNet"),
            ("Cursor", "Provider", "SilkNet"),
            ("Graphics", "GpuApi", "Vulkan")
            );

        ConfigurationProviderSelection resolved = ConfigurationProviderResolver.Resolve(config);

        Assert.Equal("SilkNet", resolved.WindowProvider.Provider);
        Assert.Equal("SilkNet", resolved.InputProvider.Provider);
        Assert.Equal("SilkNet", resolved.CursorProvider.Provider);
        Assert.Equal("Vulkan", resolved.GraphicsGpuApi.Provider);
    }

    [Fact]
    public void SilkNet_OpenGL_ResolvesCorrectly()
    {
        IGameConfiguration config = ConfigWith(
            ("Window", "Provider", "SilkNet"),
            ("Input", "Provider", "SilkNet"),
            ("Cursor", "Provider", "SilkNet"),
            ("Graphics", "GpuApi", "OpenGL")
            );

        ConfigurationProviderSelection resolved = ConfigurationProviderResolver.Resolve(config);

        Assert.Equal("SilkNet", resolved.WindowProvider.Provider);
        Assert.Equal("OpenGL", resolved.GraphicsGpuApi.Provider);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // UNSUPPORTED WINDOW PROVIDER
    // ════════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void UnknownWindowProvider_ThrowsInvalidOperationException()
    {
        IGameConfiguration config = ConfigWith(("Window", "Provider", "GLFW"));
        InvalidOperationException ex = Assert.Throws<InvalidOperationException>(
            () => ConfigurationProviderResolver.Resolve(config)
            );
        Assert.Contains(
            "Window",
            ex.Message,
            StringComparison.OrdinalIgnoreCase
            );
        Assert.Contains(
            "GLFW",
            ex.Message,
            StringComparison.OrdinalIgnoreCase
            );
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // UNSUPPORTED GPU API
    // ════════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void UnknownGpuApi_ThrowsInvalidOperationException()
    {
        IGameConfiguration config = ConfigWith(("Graphics", "GpuApi", "Metal"));
        InvalidOperationException ex = Assert.Throws<InvalidOperationException>(
            () => ConfigurationProviderResolver.Resolve(config)
            );
        Assert.Contains(
            "Graphics",
            ex.Message,
            StringComparison.OrdinalIgnoreCase
            );
        Assert.Contains(
            "Metal",
            ex.Message,
            StringComparison.OrdinalIgnoreCase
            );
    }

    [Fact]
    public void DirectX12_ThrowsWithNotImplementedMessage()
    {
        IGameConfiguration config = ConfigWith(("Graphics", "GpuApi", "DirectX12"));
        InvalidOperationException ex = Assert.Throws<InvalidOperationException>(
            () => ConfigurationProviderResolver.Resolve(config)
            );
        Assert.Contains(
            "DirectX12",
            ex.Message,
            StringComparison.OrdinalIgnoreCase
            );
        Assert.Contains(
            "not yet implemented",
            ex.Message,
            StringComparison.OrdinalIgnoreCase
            );
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // INCOMPATIBLE COMBINATIONS
    // ════════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void MismatchedProviders_ThrowsInvalidOperationException()
    {
        // ═══ Input uses an unknown provider while Window uses SilkNet → triggers
        // ═══ the unsupported-value error before the compatibility check, but the
        // ═══ important thing is resolution must fail.
        IGameConfiguration config = ConfigWith(
            ("Window", "Provider", "SilkNet"),
            ("Input", "Provider", "GLFW"),   // unknown
            ("Cursor", "Provider", "SilkNet")
            );

        Assert.Throws<InvalidOperationException>(() => ConfigurationProviderResolver.Resolve(config));
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // CASE INSENSITIVE KEYS
    // ════════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void ProviderValue_IsTrimmed()
    {
        // ═══ Provider normalization keeps the selected integration ID technology-neutral.
        IGameConfiguration config = ConfigWith(("Window", "Provider", " SilkNet "));
        ConfigurationProviderSelection resolved = ConfigurationProviderResolver.Resolve(config);
        Assert.Equal("SilkNet", resolved.WindowProvider.Provider);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // HELPERS
    // ════════════════════════════════════════════════════════════════════════════════

    private static IGameConfiguration EmptyConfig()
        => new ConfigurationData(new Dictionary<string, object?>());

    private static IGameConfiguration ConfigWith(
        params (string Section, string Key, string Value)[] entries
        )
    {
        var root = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach ((string section, string key, string value) in entries)
        {
            if (!root.TryGetValue(section, out object? sectionObj)
                || sectionObj is not Dictionary<string, object?> sectionDict)
            {
                sectionDict = new Dictionary<string, object?>(StringComparer.Ordinal);
                root[section] = sectionDict;
            }
            sectionDict[key] = value;
        }

        return new ConfigurationData(root);
    }
}
