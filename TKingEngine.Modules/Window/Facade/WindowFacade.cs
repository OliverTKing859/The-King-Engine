using TKingEngine.Abstractions.Core.Mathematics;
using TKingEngine.Abstractions.Module.Window.API;
using TKingEngine.Abstractions.Module.Window.Handle;
using TKingEngine.Abstractions.Module.Window.InputContext;

namespace TKingEngine.Modules.Window.Facade
{
    /// <summary>
    ///     Public engine-facing window API.
    ///     Delegates all operations to the active backend window.
    /// </summary>
    public sealed class WindowFacade :
        IWindow
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ 🧭 Underlying platform window — all calls delegate to this instance.
        private readonly IWindow window;

        public WindowFacade(
            IWindow window
            )
        {
            this.window = window;
        }

        // ════════════════════════════════════════════════════════════
        // PUBLIC / PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>🚩 True while the native window is open.</summary>
        public bool IsOpen => window.IsOpen;

        /// <summary>📦 Current window size in pixels.</summary>
        public Vec2D<int> Size => window.Size;

        // ════════════════════════════════════════════════════════════
        // NATIVE HANDLE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔌 Returns the platform-specific native window handle.
        /// </summary>
        /// <remarks>
        ///     Delegates to the underlying <see cref="IWindow.GetNativeHandle()"/> implementation.
        ///     Must only be accessed after the <see cref="Loaded"/> event has fired.
        /// </remarks>
        /// <returns>
        ///     An <see cref="INativeWindowHandle"/> wrapping the platform handles needed by graphics backends.
        /// </returns>
        /// <exception cref="InvalidOperationException">
        ///     Thrown when called before the window is fully initialised.
        /// </exception>
        public INativeWindowHandle GetNativeHandle() => window.GetNativeHandle();

        // ════════════════════════════════════════════════════════════
        // CREATE INPUT
        // ════════════════════════════════════════════════════════════
        /// <summary>🏗️ Creates input context bound to this window.</summary>
        public IWindowInputContext CreateInput() => window.CreateInput();

        // ════════════════════════════════════════════════════════════
        // OPERATIONS
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚀 Starts the platform event loop and blocks until the window is closed.
        ///     Should be called exactly once, by <see cref="EngineLoop.Run"/>.
        /// </summary>
        public void Run() => window.Run();

        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧹 Signals the native window to close, which will trigger the <see cref="OnClose"/> event.
        /// </summary>
        public void Close() => window.Close();

        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧭 Repositions the native window to the centre of the primary monitor.
        ///     Typically called from the <see cref="Loaded"/> handler after the GL context is ready.
        /// </summary>
        public void Center() => window.Center();

        // ════════════════════════════════════════════════════════════
        // EVENTS
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Raised once when the native window and OpenGL context are fully initialised
        ///     and ready to accept resource uploads.
        /// </summary>
        public event Action? Loaded
        {
            add => window.Loaded += value;
            remove => window.Loaded -= value;
        }

        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Raised every variable-step frame with the elapsed time in seconds
        ///     since the previous update. Drives the engine's update tick.
        /// </summary>
        public event Action<double>? Updated
        {
            add => window.Updated += value;
            remove => window.Updated -= value;
        }

        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚀 Raised every render frame with the elapsed time in seconds
        ///     since the previous render. Drives the engine's render tick.
        /// </summary>
        public event Action<double>? Rendered
        {
            add => window.Rendered += value;
            remove => window.Rendered -= value;
        }

        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     ⚠️ Raised when the native window receives a close signal (user action or <see cref="Close"/>).
        ///     The engine disposes all lifecycle systems in response to this event.
        /// </summary>
        public event Action? OnClose
        {
            add => window.OnClose += value;
            remove => window.OnClose -= value;
        }

        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     📦 Raised when the native window is resized, with the new size in pixels.
        /// </summary>
        public event Action<Vec2D<int>>? OnResize
        {
            add => window.OnResize += value;
            remove => window.OnResize -= value;
        }
    }
}
