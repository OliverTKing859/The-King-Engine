using TKingEngine.Abstractions.Engine.Core.Math;
using TKingEngine.Abstractions.Engine.Infrastructure.Window.Handle;

namespace TKingEngine.Abstractions.Engine.Infrastructure.Window
{
    /// <summary>
    /// Represents the core abstraction of a platform window within the engine.
    /// </summary>
    /// <remarks>
    /// This interface defines the lifecycle and interaction contract for any window implementation.
    /// It is consumed by higher-level systems in <see cref="TKingEngine.Core"/> and implemented in <see cref="TKingEngine.Infrastructure"/>.
    /// 
    /// The window is responsible for dispatching update and render cycles, as well as handling user-driven events
    /// such as resizing and closing.
    /// </remarks>
    public interface IWindow
    {
        // ════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════

        /// <summary>
        /// Gets the current size of the window in pixels.
        /// </summary>
        Vec2D<int> Size { get; }

        /// <summary>
        /// Gets a value indicating whether the window is currently open and running.
        /// </summary>
        bool IsOpen { get; }

        // ════════════════════════════════════════════════════════════
        // EVENTS
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Fired once when the window has been successfully created and initialized.
        /// </summary>
        event Action? Loaded;

        /// <summary>
        /// Fired every update cycle.
        /// </summary>
        /// <param name="deltaTime">Time elapsed since last update in seconds.</param>
        event Action<double>? Updated;

        /// <summary>
        /// Fired every render cycle.
        /// </summary>
        /// <param name="deltaTime">Time elapsed since last frame in seconds.</param>
        event Action<double>? Rendered;

        /// <summary>
        /// Fired when the window is requested to close.
        /// </summary>
        event Action? OnClose;

        /// <summary>
        /// Fired when the window size changes.
        /// </summary>
        /// <param name="newSize">The new size of the window.</param>
        event Action<Vec2D<int>>? OnResize;

        // ════════════════════════════════════════════════════════════
        // LIFECYCLE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Starts the main loop of the window.
        /// </summary>
        /// <remarks>
        /// This method blocks until the window is closed.
        /// It drives both update and render events.
        /// </remarks>
        void Run();

        /// <summary>
        /// Requests the window to close.
        /// </summary>
        void Close();

        /// <summary>
        /// Centers the window on the primary display.
        /// </summary>
        void Center();

        // ════════════════════════════════════════════════════════════
        // NATIVE HANDLE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Returns the platform-specific native window handle as a backend-agnostic abstraction.
        /// </summary>
        /// <remarks>
        /// Must be called <b>after</b> the window's <c>Load</c> event has fired.
        /// The handle is not available before the native window is fully initialised.
        /// </remarks>
        /// <returns>
        /// An <see cref="INativeWindowHandle"/> wrapping the underlying platform handles.
        /// </returns>
        /// <exception cref="InvalidOperationException">
        /// Thrown when the window has not been initialised yet.
        /// </exception>
        INativeWindowHandle GetNativeHandle();
    }
}
