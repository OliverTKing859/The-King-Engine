using TKingEngine.API.Core.Game;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Internal.Cursor.Settings;
using TKingEngine.Internal.Graphics.Settings;
using TKingEngine.Internal.Input.Backend.Settings;
using TKingEngine.Internal.Window.Backend.Settings;

namespace TKingEngine.Modules.Configuration;

/// <summary>
///     Resolves bootstrap configuration values into technology-neutral provider selections.
/// </summary>
/// <remarks>
///     <para>
///         Reads provider and GPU API names from the merged bootstrap configuration,
///         maps each to the corresponding neutral provider ID, and validates that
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
public static class ConfigurationProviderResolver
{
    // ════════════════════════════════════════════════════════════════════════════════
    // CONSTANTS
    // ════════════════════════════════════════════════════════════════════════════════

    private const string ProviderKey = "Provider";
    private const string GpuApiKey   = "GpuApi";

    private const string SilkNet   = "SilkNet";
    private const string Vulkan    = "Vulkan";
    private const string OpenGL    = "OpenGL";
    private const string DirectX12 = "DirectX12";

    private static readonly string[] KnownWindowProviders = [SilkNet];
    private static readonly string[] KnownInputProviders  = [SilkNet];
    private static readonly string[] KnownCursorProviders = [SilkNet];
    private static readonly string[] KnownGraphicsGpuApis = [Vulkan, OpenGL];

    // ════════════════════════════════════════════════════════════════════════════════
    // RESOLVE
    // ════════════════════════════════════════════════════════════════════════════════

    /// <summary>
    ///     Resolves the bootstrap configuration into a fully typed
    ///     <see cref="ConfigurationProviderSelection"/>.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    ///     Thrown when a configured value is unrecognised, not yet implemented, or
    ///     the selected combination of providers is incompatible.
    /// </exception>
    public static ConfigurationProviderSelection Resolve(IGameConfiguration config, ILogger? logger = null)
    {
        ArgumentNullException.ThrowIfNull(config);

        WindowBackendSettings window   = ResolveWindowProvider(config);
        InputSettings         input    = ResolveInputProvider(config);
        CursorSettings        cursor   = ResolveCursorProvider(config);
        GraphicsSettings      graphics = ResolveGraphicsGpuApi(config);

        ValidateCompatibility(
            window,
            input,
            cursor,
            graphics
            );

        logger?.Info(
            LogCategory.Core,
            nameof(ConfigurationProviderResolver),
            $"Bootstrap resolved — Window: {window.Provider}, "
            + $"Input: {input.Provider}, "
            + $"Cursor: {cursor.Provider}, "
            + $"GraphicsGpuApi: {graphics.Provider}."
            );

        return new ConfigurationProviderSelection(
            window,
            input,
            cursor,
            graphics
            );
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // PROVIDER RESOLUTION
    // ════════════════════════════════════════════════════════════════════════════════

    private static WindowBackendSettings ResolveWindowProvider(IGameConfiguration config)
    {
        string provider = ReadString(
            config,
            "Window",
            ProviderKey
            ) ?? SilkNet;

        return provider switch
        {
            SilkNet => new WindowBackendSettings(SilkNet),
            _ => throw MakeUnsupportedException(
                "Window",
                ProviderKey,
                provider,
                KnownWindowProviders
                )
        };
    }

    private static InputSettings ResolveInputProvider(IGameConfiguration config)
    {
        string provider = ReadString(
            config,
            "Input",
            ProviderKey
            ) ?? SilkNet;

        return provider switch
        {
            SilkNet => new InputSettings(SilkNet),
            _ => throw MakeUnsupportedException(
                "Input",
                ProviderKey,
                provider,
                KnownInputProviders
                )
        };
    }

    private static CursorSettings ResolveCursorProvider(IGameConfiguration config)
    {
        string provider = ReadString(
            config,
            "Cursor",
            ProviderKey
            ) ?? SilkNet;

        return provider switch
        {
            SilkNet => new CursorSettings(SilkNet),
            _ => throw MakeUnsupportedException(
                "Cursor",
                ProviderKey,
                provider,
                KnownCursorProviders
                )
        };
    }

    private static GraphicsSettings ResolveGraphicsGpuApi(IGameConfiguration config)
    {
        string gpuApi = ReadString(
            config,
            "Graphics",
            GpuApiKey
            ) ?? Vulkan;

        return gpuApi switch
        {
            Vulkan => new GraphicsSettings(Vulkan),
            OpenGL => new GraphicsSettings(OpenGL),
            DirectX12 => throw new InvalidOperationException(
                $"Bootstrap configuration requested {gpuApi} as the graphics GPU API, "
                + "but DirectX12 is not yet implemented in this build. "
                + $"Available GPU APIs: {string.Join(", ", KnownGraphicsGpuApis)}."
                ),
            _ => throw MakeUnsupportedException(
                "Graphics",
                GpuApiKey,
                gpuApi,
                KnownGraphicsGpuApis
                )
        };
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // COMPATIBILITY VALIDATION
    // ════════════════════════════════════════════════════════════════════════════════

    private static void ValidateCompatibility(
        WindowBackendSettings window,
        InputSettings         input,
        CursorSettings        cursor,
        GraphicsSettings      graphics
        )
    {
        // ═══ Windowing, input, and cursor are provided by the same wrapper library.
        // ═══ Mixing providers from different wrappers is not currently supported.
        bool silkWindow = string.Equals(
            window.Provider,
            SilkNet,
            StringComparison.OrdinalIgnoreCase
            );
        bool silkInput  = string.Equals(
            input.Provider,
            SilkNet,
            StringComparison.OrdinalIgnoreCase
            );
        bool silkCursor = string.Equals(
            cursor.Provider,
            SilkNet,
            StringComparison.OrdinalIgnoreCase
            );

        if (silkWindow != silkInput || silkWindow != silkCursor)
        {
            throw new InvalidOperationException(
                "Window, Input, and Cursor must use the same provider wrapper. "
                + $"Got: Window={window.Provider}, Input={input.Provider}, "
                + $"Cursor={cursor.Provider}. "
                + "Use the same provider for all three (e.g. all 'SilkNet')."
                );
        }

        // ═══ No cross-provider GPU API restrictions currently apply.
        _ = graphics;
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // HELPER METHODS
    // ════════════════════════════════════════════════════════════════════════════════

    private static string? ReadString(
        IGameConfiguration config,
        string             section,
        string             key
        )
    {
        config.TryGet(
            section,
            key,
            out string? value
            );

        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static InvalidOperationException MakeUnsupportedException(
        string   section,
        string   key,
        string   value,
        string[] known
        )
        => new(
            $"Bootstrap configuration '[{section}] {key} = \"{value}\"' is not supported. "
            + $"Available values: {string.Join(", ", known)}."
            );
}
