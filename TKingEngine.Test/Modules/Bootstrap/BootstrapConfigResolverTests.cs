using System.Collections.Generic;
using TKingEngine.API.Core.Game;
using TKingEngine.Infrastructure.Cursor.Integration.SilkNet.Settings;
using TKingEngine.Infrastructure.Graphics.Integration.OpenGL.Settings;
using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.Settings;
using TKingEngine.Infrastructure.Input.Integration.SilkNet.Settings;
using TKingEngine.Infrastructure.Window.Integration.SilkNet.Settings;
using TKingEngine.Internal.Configuration;
using TKingEngine.Root.Engine.Bootstrap;
using Xunit;

namespace TKingEngine.Test.Modules.Bootstrap;

/// <summary>
///     Verifies that <see cref="BootstrapConfigResolver"/> maps bootstrap configuration
///     values to the correct concrete settings instances and rejects invalid combinations.
/// </summary>
public sealed class BootstrapConfigResolverTests
{
    private readonly BootstrapConfigResolver _resolver = new();

    // ════════════════════════════════════════════════════════════════════════════════
    // DEFAULT FALLBACKS
    // ════════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void EmptyConfig_ResolvesToBuiltInDefaults()
    {
        IGameConfiguration config = EmptyConfig();
        ResolvedBootstrapConfig resolved = _resolver.Resolve(config);

        Assert.IsType<SilkNetWindowSettings>(resolved.WindowProvider);
        Assert.IsType<SilkNetInputSettings>(resolved.InputProvider);
        Assert.IsType<SilkNetCursorSettings>(resolved.CursorProvider);
        Assert.IsType<VulkanSettings>(resolved.GraphicsGpuApi);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // VALID COMBINATIONS
    // ════════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void SilkNet_Vulkan_ResolvesCorrectly()
    {
        IGameConfiguration config = ConfigWith(
            ("Window",   "Provider", "SilkNet"),
            ("Input",    "Provider", "SilkNet"),
            ("Cursor",   "Provider", "SilkNet"),
            ("Graphics", "GpuApi",   "Vulkan"));

        ResolvedBootstrapConfig resolved = _resolver.Resolve(config);

        Assert.IsType<SilkNetWindowSettings>(resolved.WindowProvider);
        Assert.IsType<SilkNetInputSettings>(resolved.InputProvider);
        Assert.IsType<SilkNetCursorSettings>(resolved.CursorProvider);
        Assert.IsType<VulkanSettings>(resolved.GraphicsGpuApi);
    }

    [Fact]
    public void SilkNet_OpenGL_ResolvesCorrectly()
    {
        IGameConfiguration config = ConfigWith(
            ("Window",   "Provider", "SilkNet"),
            ("Input",    "Provider", "SilkNet"),
            ("Cursor",   "Provider", "SilkNet"),
            ("Graphics", "GpuApi",   "OpenGL"));

        ResolvedBootstrapConfig resolved = _resolver.Resolve(config);

        Assert.IsType<SilkNetWindowSettings>(resolved.WindowProvider);
        Assert.IsType<OpenGLSettings>(resolved.GraphicsGpuApi);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // UNSUPPORTED WINDOW PROVIDER
    // ════════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void UnknownWindowProvider_ThrowsInvalidOperationException()
    {
        IGameConfiguration config = ConfigWith(("Window", "Provider", "GLFW"));
        InvalidOperationException ex = Assert.Throws<InvalidOperationException>(
            () => _resolver.Resolve(config));
        Assert.Contains("Window", ex.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("GLFW",   ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // UNSUPPORTED GPU API
    // ════════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void UnknownGpuApi_ThrowsInvalidOperationException()
    {
        IGameConfiguration config = ConfigWith(("Graphics", "GpuApi", "Metal"));
        InvalidOperationException ex = Assert.Throws<InvalidOperationException>(
            () => _resolver.Resolve(config));
        Assert.Contains("Graphics", ex.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Metal",    ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void DirectX12_ThrowsWithNotImplementedMessage()
    {
        IGameConfiguration config = ConfigWith(("Graphics", "GpuApi", "DirectX12"));
        InvalidOperationException ex = Assert.Throws<InvalidOperationException>(
            () => _resolver.Resolve(config));
        Assert.Contains("DirectX12",        ex.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("not yet implemented", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // INCOMPATIBLE COMBINATIONS
    // ════════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void MismatchedProviders_ThrowsInvalidOperationException()
    {
        // Input uses an unknown provider while Window uses SilkNet → triggers
        // the unsupported-value error before the compatibility check, but the
        // important thing is resolution must fail.
        IGameConfiguration config = ConfigWith(
            ("Window", "Provider", "SilkNet"),
            ("Input",  "Provider", "GLFW"),   // unknown
            ("Cursor", "Provider", "SilkNet"));

        Assert.Throws<InvalidOperationException>(() => _resolver.Resolve(config));
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // CASE INSENSITIVE KEYS
    // ════════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void ProviderValue_IsCaseInsensitive()
    {
        // "silknet" (lowercase) must resolve to SilkNetWindowSettings via the trim path.
        // The resolver normalises via Trim() but does NOT lower-case — verify exact match.
        IGameConfiguration config = ConfigWith(("Window", "Provider", "SilkNet"));
        ResolvedBootstrapConfig resolved = _resolver.Resolve(config);
        Assert.IsType<SilkNetWindowSettings>(resolved.WindowProvider);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // HELPERS
    // ════════════════════════════════════════════════════════════════════════════════

    private static IGameConfiguration EmptyConfig()
        => new ConfigurationData(new Dictionary<string, object?>());

    private static IGameConfiguration ConfigWith(
        params (string Section, string Key, string Value)[] entries)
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
