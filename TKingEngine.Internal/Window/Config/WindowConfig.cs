using TKingEngine.API.Module.Window;

namespace TKingEngine.Internal.Window.Config
{
    /// <summary>
    ///     Blueprint for the internal Window configuration boundary.
    /// </summary>
    /// <remarks>
    ///     This boundary record is intentionally not wired into the current module or
    ///     infrastructure construction path yet. It documents the data that may cross
    ///     the internal Window boundary without copying backend-specific settings into
    ///     the Window domain.
    ///
    ///     The later module reconstruction must map the public configuration to this
    ///     boundary representation explicitly rather than making this type a wrapper
    ///     around infrastructure data.
    /// </remarks>
    internal sealed record WindowConfig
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
