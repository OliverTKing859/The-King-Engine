namespace TKingEngine.Internal.Window.Config
{
    using TKingEngine.API.Module.Window;
    /// <summary>
    ///     📋 Immutable backend-independent configuration record for window creation and surface setup.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Contains platform-agnostic settings such as window title, dimensions, and display modes.
    ///         Used by window backend resolvers alongside specific backend settings during engine startup.
    ///     </para>
    /// </remarks>
    internal sealed record WindowConfig
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📄 Window title text displayed in the OS desktop environment and title bar.</summary>
        public string Title { get; init; } = "TKing Engine";

        /// <summary>📦 Requested initial window width in pixels.</summary>
        public int Width { get; init; } = 1280;

        /// <summary>📦 Requested initial window height in pixels.</summary>
        public int Height { get; init; } = 720;

        /// <summary>🔼 Controls whether the window frame permits dynamic user resizing.</summary>
        public bool Resizable { get; init; } = true;

        /// <summary>Initial neutral window presentation mode.</summary>
        public WindowMode Mode { get; init; } = WindowMode.Windowed;
    }
}
