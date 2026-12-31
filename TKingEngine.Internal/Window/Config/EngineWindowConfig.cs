using TKingEngine.API.Module.Window;

namespace TKingEngine.Internal.Window.Config
{
    /// <summary>
    ///     Initial window options mapped from game and engine configuration.
    /// </summary>
    /// <remarks>
    ///     This backend-neutral record crosses the public Window boundary. The Window
    ///     module maps its title, dimensions, and resizable preference to its platform device.
    /// </remarks>
    public sealed record EngineWindowConfig
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>Game-composed title for the initial window.</summary>
        public string Title { get; init; } = "Game";

        /// <summary>Requested initial width in pixels.</summary>
        public int Width    { get; init; } = 1280;

        /// <summary>Requested initial height in pixels.</summary>
        public int Height   { get; init; } = 720;

        /// <summary>Requested TKE presentation mode.</summary>
        public WindowMode Mode { get; init; } = WindowMode.Windowed;

        /// <summary>Whether the window should permit user resizing.</summary>
        public bool Resizable  { get; init; } = true;
    }
}
