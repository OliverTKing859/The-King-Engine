using TKingEngine.API.Module.Window;

using TKingEngine.Internal.Window;
using TKingEngine.Internal.Window.Context.Handle;

using TKingEngine.Mathematics.Albredo.Vector2;

namespace TKingEngine.Modules.Window.Facade
{
    /// <summary>
    ///     🧰 Provides the module-level facade for an underlying <see cref="IWindow"/> implementation.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <see cref="WindowFacade"/> implements <see cref="IWindow"/> by delegating
    ///         window properties, lifecycle operations, and events to the wrapped window instance.
    ///     </para>
    ///     <para>
    ///         🔗 The facade does not implement the underlying window behavior itself;
    ///         it forwards the defined operations to the wrapped <see cref="IWindow"/>.
    ///     </para>
    /// </remarks>
    internal sealed class WindowFacade : IWindow
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🪟 The underlying window implementation receiving delegated operations.
        /// </summary>
        private readonly IWindow window;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     📦 Gets the current size of the underlying window in pixels.
        /// </summary>
        public WindowId Id => window.Id;
        public Vec2I<int> ClientExtent => window.ClientExtent;
        public Vec2I<int> FramebufferExtent => window.FramebufferExtent;
        public Vec2I<int> Size => window.Size;

        /// <summary>
        ///     🚩 Gets a value indicating whether the underlying window is currently open.
        /// </summary>
        public bool       IsOpen => window.IsOpen;

        /// <summary>Gets whether the underlying window currently owns input focus.</summary>
        public bool       IsFocused => window.IsFocused;
        public bool IsMinimized => window.IsMinimized;
        public bool HasPendingResize => window.HasPendingResize;
        public WindowMode Mode => window.Mode;
        public WindowState State => window.State;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="WindowFacade"/> class.
        /// </summary>
        /// <param name="window">🪟 The underlying <see cref="IWindow"/> implementation to wrap.</param>
        public WindowFacade(IWindow window)
        {
            ArgumentNullException.ThrowIfNull(window);

            this.window = window;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // OPERATIONS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚀 Starts the execution loop of the underlying window.
        /// </summary>
        /// <remarks>
        ///     Delegates execution to the wrapped <see cref="IWindow"/> implementation.
        /// </remarks>
        public void Run()
            => window.Run();

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧹 Requests the underlying window to initiate its shutdown sequence.
        /// </summary>
        public void Close()
            => window.Close();

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧭 Positions the underlying window at the center of the primary display monitor.
        /// </summary>
        public void Center()
            => window.Center();

        public void SetMode(WindowMode mode)
            => window.SetMode(mode);

        // ════════════════════════════════════════════════════════════════════════════════
        // EVENTS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🟢 Raised when the underlying window has completed its initialization.
        /// </summary>
        public event Action? Loaded
        {
            add    => window.Loaded += value;
            remove => window.Loaded -= value;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Raised for each update tick of the underlying window.
        /// </summary>
        public event Action<double>? Updated
        {
            add    => window.Updated += value;
            remove => window.Updated -= value;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🖥️ Raised for each render tick of the underlying window.
        /// </summary>
        public event Action<double>? Rendered
        {
            add    => window.Rendered += value;
            remove => window.Rendered -= value;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     ⚠️ Raised when the underlying window receives a request to close.
        /// </summary>
        public event Action? OnClose
        {
            add    => window.OnClose += value;
            remove => window.OnClose -= value;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🪟 Raised when the dimensions of the underlying window change.
        /// </summary>
        public event Action<Vec2I<int>>? OnResize
        {
            add    => window.OnResize += value;
            remove => window.OnResize -= value;
        }
    }
}
