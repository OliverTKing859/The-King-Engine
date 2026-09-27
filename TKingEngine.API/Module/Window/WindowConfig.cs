namespace TKingEngine.API.Module.Window
{
    /// <summary>Platform-neutral window specification supplied by game composition.</summary>
    /// <remarks>
    ///     The title belongs to the game composition and is intentionally not part of
    ///     the general runtime Window API. Native presentation and graphics details are
    ///     resolved by the engine and its infrastructure.
    /// </remarks>
    public sealed record WindowConfig
    {
        /// <summary>Requested initial width in pixels.</summary>
        public int Width { get; init; } = 1280;

        /// <summary>Requested initial height in pixels.</summary>
        public int Height { get; init; } = 720;

        /// <summary>Requested initial presentation mode.</summary>
        public WindowMode Mode { get; init; } = WindowMode.Windowed;

        /// <summary>Whether the window should permit user resizing.</summary>
        /// <remarks>Runtime resize behavior is handled by a later engine phase.</remarks>
        public bool Resizable { get; init; } = true;
    }
}
