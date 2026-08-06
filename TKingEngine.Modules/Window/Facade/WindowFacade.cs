using TKingEngine.Abstractions.Module.Window.API;
using TKingEngine.Abstractions.Module.Window.Handle;
using TKingEngine.Abstractions.Module.Window.InputContext;
using TKingEngine.Mathematics.Albredo.Vector2;

namespace TKingEngine.Modules.Window.Facade
{
    /// <summary>
    ///     🧰 Concrete facade that delegates all operations defined by <see cref="IWindow"/> to an underlying platform window implementation.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <see cref="WindowFacade"/> provides a stable engine-facing wrapper around an underlying <see cref="IWindow"/> implementation.
    ///         All properties, methods and events are transparently delegated while hiding the concrete backend implementation.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="IWindow"/>
    ///         <seealso cref="IWindowHost"/>
    ///         <seealso cref="INativeWindowHandle"/>
    ///     </para>
    /// </remarks>
    public sealed class WindowFacade : IWindow
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🪟 <i>Underlying platform window delegate.</i></summary>
        private readonly IWindow window;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 Current window size in pixels.</summary>
        public Vec2I<int> Size   => window.Size;

        /// <summary>🚩 Indicates whether the native platform window is currently open.</summary>
        public bool       IsOpen => window.IsOpen;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new facade that delegates all operations to the specified <see cref="IWindow"/> implementation.
        /// </summary>
        /// <param name="window">🪟 <i>The underlying platform window instance to wrap and delegate calls to.</i></param>
        public WindowFacade(IWindow window)
        {
            this.window = window;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // NATIVE HANDLE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔌 Retrieves the platform-specific native window handle from the underlying window implementation.
        /// </summary>
        /// <remarks>
        ///     Delegates execution to <see cref="IWindow.GetNativeHandle"/>. Access must only occur after the window has finished initialization.
        /// </remarks>
        /// <returns>An <see cref="INativeWindowHandle"/> containing native window pointers for graphics API context setup.</returns>
        /// <exception cref="InvalidOperationException">
        ///     Thrown when called before the underlying window system has completed initialization.
        /// </exception>
        public INativeWindowHandle GetNativeHandle()
            => window.GetNativeHandle();

        // ════════════════════════════════════════════════════════════════════════════════
        // CREATE INPUT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🎮 Creates an input context associated with the underlying window implementation.</summary>
        public IWindowInputContext CreateInput()
            => window.CreateInput();

        // ════════════════════════════════════════════════════════════════════════════════
        // OPERATIONS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚀 Delegates execution to the wrapped window implementation, starting its native event loop.
        /// </summary>
        /// <remarks>
        ///     Delegates execution to the wrapped window instance. This call is blocking and drives the engine main loop.
        /// </remarks>
        public void Run()
            => window.Run();

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🧹 Signals the underlying native window to initiate its close sequence.</summary>
        public void Close()
            => window.Close();

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🧭 Positions the native window at the center of the primary display screen.</summary>
        public void Center()
            => window.Center();

        // ════════════════════════════════════════════════════════════════════════════════
        // EVENTS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🟢 Raised once when the native window and graphics context are fully initialized.</summary>
        public event Action? Loaded
        {
            add    => window.Loaded += value;
            remove => window.Loaded -= value;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔄 Raised every update step with the elapsed delta time in seconds.</summary>
        public event Action<double>? Updated
        {
            add    => window.Updated += value;
            remove => window.Updated -= value;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖥️ Raised every render step with the elapsed delta time in seconds.</summary>
        public event Action<double>? Rendered
        {
            add    => window.Rendered += value;
            remove => window.Rendered -= value;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>⚠️ Raised when the native window receives a close request.</summary>
        public event Action? OnClose
        {
            add    => window.OnClose += value;
            remove => window.OnClose -= value;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🪟 Raised when the native window dimensions change, delivering the updated pixel size.</summary>
        public event Action<Vec2I<int>>? OnResize
        {
            add    => window.OnResize += value;
            remove => window.OnResize -= value;
        }
    }
}
