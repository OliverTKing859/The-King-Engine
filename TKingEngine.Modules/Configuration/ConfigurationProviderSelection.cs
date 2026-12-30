using TKingEngine.Internal.Cursor.Settings;
using TKingEngine.Internal.Graphics.Settings;
using TKingEngine.Internal.Input.Backend.Settings;
using TKingEngine.Internal.Window.Backend.Settings;

namespace TKingEngine.Modules.Configuration;

/// <summary>Immutable, technology-neutral backend selections resolved from configuration.</summary>
public sealed record ConfigurationProviderSelection
{
    /// <summary>Selected Window backend provider.</summary>
    public WindowBackendSettings WindowProvider { get; }

    /// <summary>Selected Input backend provider.</summary>
    public InputSettings InputProvider { get; }

    /// <summary>Selected Cursor backend provider.</summary>
    public CursorSettings CursorProvider { get; }

    /// <summary>Selected Graphics API provider.</summary>
    public GraphicsSettings GraphicsGpuApi { get; }

    /// <summary>Creates the immutable provider selection for the initial module graph.</summary>
    public ConfigurationProviderSelection(
        WindowBackendSettings windowProvider,
        InputSettings         inputProvider,
        CursorSettings        cursorProvider,
        GraphicsSettings      graphicsGpuApi
        )
    {
        WindowProvider = windowProvider ?? throw new ArgumentNullException(nameof(windowProvider));
        InputProvider  = inputProvider  ?? throw new ArgumentNullException(nameof(inputProvider));
        CursorProvider = cursorProvider ?? throw new ArgumentNullException(nameof(cursorProvider));
        GraphicsGpuApi = graphicsGpuApi ?? throw new ArgumentNullException(nameof(graphicsGpuApi));
    }
}
