using TKingEngine.Mathematics.Albredo.Vector2;

namespace TKingEngine.API.Module.Window
{
    /// <summary>
    ///     🤝 Defines the fundamental window contract for window metrics, lifecycle control,
    ///     and runtime lifecycle events.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <see cref="IWindow"/> provides access to the current window state and exposes
    ///         operations for controlling the window lifecycle.
    ///     </para>
    ///     <para>
    ///         It also defines events for window initialization, update and render ticks,
    ///         close requests, and window size changes.
    ///     </para>
    /// </remarks>
    public interface IWindow
    {
        /// <summary>Gets the engine-owned identity of this window instance.</summary>
        WindowId Id { get; }

        /// <summary>Gets the client-area extent in pixels.</summary>
        Vec2I<int> ClientExtent { get; }

        /// <summary>Gets the framebuffer extent in pixels.</summary>
        Vec2I<int> FramebufferExtent { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     📦 Gets the current width and height of the window in pixels.
        /// </summary>
        Vec2I<int> Size   { get; }

        /// <summary>
        ///     🚩 Gets a value indicating whether the window is currently open.
        /// </summary>
        bool IsOpen { get; }

        /// <summary>Gets whether the window currently owns input focus.</summary>
        bool IsFocused { get; }

        /// <summary>Gets whether the window currently has a zero-sized/minimized surface.</summary>
        bool IsMinimized { get; }

        /// <summary>Gets whether a resize has not yet been consumed by downstream systems.</summary>
        bool HasPendingResize { get; }

        WindowMode Mode { get; }

        /// <summary>Gets the explicit lifecycle state of this window.</summary>
        WindowState State { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚀 Starts the window execution loop.
        /// </summary>
        /// <remarks>
        ///     The execution loop typically blocks until the window is closed and is
        ///     responsible for processing window events and dispatching update and render ticks.
        /// </remarks>
        void Run();
        /// <summary>
        ///     🧹 Requests the window to initiate its shutdown sequence.
        /// </summary>
        void Close();
        /// <summary>
        ///     🧭 Positions the window at the center of the primary display monitor.
        /// </summary>
        void Center();

        void SetMode(WindowMode mode);

        // ════════════════════════════════════════════════════════════════════════════════
        // EVENTS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🟢 Raised once when the window has been created and its underlying context
        ///     initialization is complete.
        /// </summary>
        event Action?             Loaded;
        /// <summary>
        ///     🔄 Raised during each update tick with the elapsed delta time in seconds.
        /// </summary>
        event Action<double>?     Updated;
        /// <summary>
        ///     🖥️ Raised during each render tick with the elapsed delta time in seconds.
        /// </summary>
        event Action<double>?     Rendered;
        /// <summary>
        ///     ⚠️ Raised when the native window receives a request to close.
        /// </summary>
        event Action?             OnClose;
        /// <summary>
        ///     🪟 Raised when the window dimensions change, providing the updated pixel dimensions.
        /// </summary>
        event Action<Vec2I<int>>? OnResize;
    }
}
