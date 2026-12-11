using TKingEngine.API.Core.Game;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.Infrastructure.Cursor.Integration.SilkNet.Settings;
using TKingEngine.Infrastructure.Graphics.Integration.OpenGL.Settings;
using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.Settings;
using TKingEngine.Infrastructure.Input.Integration.SilkNet.Settings;
using TKingEngine.Infrastructure.Window.Integration.SilkNet.Settings;
using TKingEngine.Internal.Cursor.Settings;
using TKingEngine.Internal.Graphics.Settings;
using TKingEngine.Internal.Input.Backend.Settings;
using TKingEngine.Internal.Window.Backend.Settings;

namespace TKingEngine.Root.Engine.Bootstrap;

/// <summary>
///     Resolves bootstrap configuration values into concrete backend settings instances.
/// </summary>
/// <remarks>
///     <para>
///         Reads provider and GPU API names from the merged bootstrap configuration,
///         maps each to the corresponding internal settings marker, and validates that
///         the selected combination is supported on the current platform.
///     </para>
///     <para>
///         When a key is absent the resolver falls back to the built-in default for that
///         slot. Unknown or unimplemented values throw <see cref="InvalidOperationException"/>.
///     </para>
///     <para>
///         Supported TOML keys and values:
///         <list type="table">
///             <item><term>[Window] Provider</term><description>"SilkNet"</description></item>
///             <item><term>[Input]  Provider</term><description>"SilkNet"</description></item>
///             <item><term>[Cursor] Provider</term><description>"SilkNet"</description></item>
///             <item><term>[Graphics] GpuApi</term><description>"Vulkan", "OpenGL"</description></item>
///         </list>
///     </para>
/// </remarks>
internal sealed class BootstrapConfigResolver
{
    // ════════════════════════════════════════════════════════════════════════════════
    // CONSTANTS
    // ════════════════════════════════════════════════════════════════════════════════

    private const string ProviderKey = "Provider";
    private const string GpuApiKey   = "GpuApi";

    private const string SilkNet  = "SilkNet";
    private const string Vulkan   = "Vulkan";
    private const string OpenGL   = "OpenGL";
    private const string DirectX12 = "DirectX12";

    private static readonly string[] KnownWindowProviders = [SilkNet];
    private static readonly string[] KnownInputProviders  = [SilkNet];
    private static readonly string[] KnownCursorProviders = [SilkNet];
    private static readonly string[] KnownGraphicsGpuApis = [Vulkan, OpenGL];

    // ════════════════════════════════════════════════════════════════════════════════
    // FIELDS
    // ════════════════════════════════════════════════════════════════════════════════

    private readonly ILogger? _logger;

    // ════════════════════════════════════════════════════════════════════════════════
    // CONSTRUCTOR
    // ════════════════════════════════════════════════════════════════════════════════

    public BootstrapConfigResolver(ILogger? logger = null) => _logger = logger;

    // ════════════════════════════════════════════════════════════════════════════════
    // RESOLVE
    // ════════════════════════════════════════════════════════════════════════════════

    /// <summary>
    ///     Resolves the bootstrap configuration into a fully typed
    ///     <see cref="ResolvedBootstrapConfig"/>.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    ///     Thrown when a configured value is unrecognised, not yet implemented, or
    ///     the selected combination of providers is incompatible.
    /// </exception>
    public ResolvedBootstrapConfig Resolve(IGameConfiguration config)
    {
        ArgumentNullException.ThrowIfNull(config);

        WindowBackendSettings window   = ResolveWindowProvider(config);
        InputSettings         input    = ResolveInputProvider(config);
        CursorSettings        cursor   = ResolveCursorProvider(config);
        GraphicsSettings      graphics = ResolveGraphicsGpuApi(config);

        ValidateCompatibility(window, input, cursor, graphics);

        _logger?.Info(
            LogCategory.Core,
            nameof(BootstrapConfigResolver),
            $"Bootstrap resolved — Window: {window.GetType().Name}, "
            + $"Input: {input.GetType().Name}, "
            + $"Cursor: {cursor.GetType().Name}, "
            + $"GraphicsGpuApi: {graphics.GetType().Name}.");

        return new ResolvedBootstrapConfig(window, input, cursor, graphics);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // PROVIDER RESOLUTION
    // ════════════════════════════════════════════════════════════════════════════════

    private WindowBackendSettings ResolveWindowProvider(IGameConfiguration config)
    {
        string provider = ReadString(config, "Window", ProviderKey) ?? SilkNet;

        return provider switch
        {
            SilkNet => new SilkNetWindowSettings(),
            _ => throw MakeUnsupportedException("Window", ProviderKey, provider, KnownWindowProviders)
        };
    }

    private InputSettings ResolveInputProvider(IGameConfiguration config)
    {
        string provider = ReadString(config, "Input", ProviderKey) ?? SilkNet;

        return provider switch
        {
            SilkNet => new SilkNetInputSettings(),
            _ => throw MakeUnsupportedException("Input", ProviderKey, provider, KnownInputProviders)
        };
    }

    private CursorSettings ResolveCursorProvider(IGameConfiguration config)
    {
        string provider = ReadString(config, "Cursor", ProviderKey) ?? SilkNet;

        return provider switch
        {
            SilkNet => new SilkNetCursorSettings(),
            _ => throw MakeUnsupportedException("Cursor", ProviderKey, provider, KnownCursorProviders)
        };
    }

    private GraphicsSettings ResolveGraphicsGpuApi(IGameConfiguration config)
    {
        string gpuApi = ReadString(config, "Graphics", GpuApiKey) ?? Vulkan;

        return gpuApi switch
        {
            Vulkan => new VulkanSettings(),
            OpenGL => new OpenGLSettings(),
            DirectX12 => throw new InvalidOperationException(
                $"Bootstrap configuration requested {gpuApi} as the graphics GPU API, "
                + "but DirectX12 is not yet implemented in this build. "
                + $"Available GPU APIs: {string.Join(", ", KnownGraphicsGpuApis)}."),
            _ => throw MakeUnsupportedException("Graphics", GpuApiKey, gpuApi, KnownGraphicsGpuApis)
        };
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // COMPATIBILITY VALIDATION
    // ════════════════════════════════════════════════════════════════════════════════

    private static void ValidateCompatibility(
        WindowBackendSettings window,
        InputSettings         input,
        CursorSettings        cursor,
        GraphicsSettings      graphics)
    {
        // Windowing, input, and cursor are provided by the same wrapper library.
        // Mixing providers from different wrappers is not currently supported.
        bool silkWindow = window is SilkNetWindowSettings;
        bool silkInput  = input  is SilkNetInputSettings;
        bool silkCursor = cursor is SilkNetCursorSettings;

        if (silkWindow != silkInput || silkWindow != silkCursor)
        {
            throw new InvalidOperationException(
                "Window, Input, and Cursor must use the same provider wrapper. "
                + $"Got: Window={window.GetType().Name}, Input={input.GetType().Name}, "
                + $"Cursor={cursor.GetType().Name}. "
                + "Use the same provider for all three (e.g. all 'SilkNet').");
        }

        // No cross-provider GPU API restrictions currently apply.
        _ = graphics;
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // HELPERS
    // ════════════════════════════════════════════════════════════════════════════════

    private static string? ReadString(IGameConfiguration config, string section, string key)
    {
        config.TryGet(section, key, out string? value);
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static InvalidOperationException MakeUnsupportedException(
        string   section,
        string   key,
        string   value,
        string[] known)
        => new(
            $"Bootstrap configuration '[{section}] {key} = \"{value}\"' is not supported. "
            + $"Available values: {string.Join(", ", known)}.");
}
