namespace TKingEngine.Abstractions.Infrastructure.Windowing.Backend.Config
{
    /// <summary>
    ///     ⚙️ Backend-independent window configuration.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Passed to <see cref="IWindowBackendResolver.Resolve"/> alongside
    ///         <see cref="WindowBackendSettings"/> to configure window creation.
    ///     </para>
    ///
    ///     <para>
    ///         Contains platform-agnostic settings such as title, size,
    ///         fullscreen mode, and window state.
    ///     </para>
    ///
    ///     <para>
    ///         No backend-specific types (Silk.NET, GLFW, SDL) may appear here.
    ///     </para>
    ///
    ///     <para>
    ///         Layer: <c>TKingEngine.Abstractions</c>.
    ///     </para>
    /// </remarks>
    public sealed record WindowConfig
    {
        /// <summary>📝 Window title displayed in the title bar.</summary>
        public string Title { get; init; } = "King Engine";

        /// <summary>📐 Window width in pixels.</summary>
        public int Width { get; init; } = 1280;

        /// <summary>📐 Window height in pixels.</summary>
        public int Height { get; init; } = 720;

        /// <summary>🖥️ Whether the window should start in fullscreen mode.</summary>
        public bool Fullscreen { get; init; } = false;

        /// <summary>🔄 Whether the window should be resizable.</summary>
        public bool Resizable { get; init; } = true;

        /// <summary>🎨 Whether the window should be borderless.</summary>
        public bool Borderless { get; init; } = false;
    }
}
