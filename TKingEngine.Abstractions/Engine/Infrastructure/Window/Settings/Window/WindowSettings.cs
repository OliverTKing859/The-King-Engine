namespace TKingEngine.Abstractions.Engine.Infrastructure.Window.Settings.Window
{
    /// <summary>
    /// Represents configuration settings used to initialize a window instance.
    /// </summary>
    /// <remarks>
    /// These settings are typically provided during engine bootstrap and consumed
    /// by the platform-specific implementation in <see cref="TKingEngine.Infrastructure"/>.
    /// </remarks>
    public sealed class WindowSettings
    {
        // ════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Gets the window title.
        /// </summary>
        public string Title { get; init; } = "Create your Adventure";

        /// <summary>
        /// Gets the initial width of the window in pixels.
        /// </summary>
        public int Width { get; init; } = 1920;

        /// <summary>
        /// Gets the initial height of the window in pixels.
        /// </summary>
        public int Height { get; init; } = 1080;

        /// <summary>
        /// Gets a value indicating whether vertical synchronization is enabled.
        /// </summary>
        /// <remarks>
        /// VSync synchronizes frame rendering with the monitor refresh rate to prevent tearing.
        /// </remarks>
        public bool VSync { get; init; } = true;

        /// <summary>
        /// Gets a value indicating whether the window should start in fullscreen mode.
        /// </summary>
        public bool Fullscreen { get; init; } = false;
    }
}
