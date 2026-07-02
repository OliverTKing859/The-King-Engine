using TKingEngine.Abstractions.Core.Math;
using TKingEngine.Abstractions.Infrastructure.Windowing.Backend.Window.Handle;
using TKingEngine.Abstractions.Infrastructure.Windowing.Backend.Window.WindowInputContext;

namespace TKingEngine.Abstractions.Infrastructure.Windowing.Backend.Window
{
    /// <summary>
    ///     ⚙️ Core abstraction of a platform window within the engine.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <see cref="IWindow"/> defines the lifecycle and interaction contract
    ///         for all platform-specific window implementations.
    ///     </para>
    ///
    ///     <para>
    ///         It is consumed by the Core Layer and implemented inside Infrastructure,
    ///         acting as the primary bridge between OS-level windowing and engine systems.
    ///     </para>
    ///
    ///     <para>
    ///         The window is responsible for driving:
    ///         update loop, render loop, and user interaction events.
    ///     </para>
    /// </remarks>
    public interface IWindow
    {
        // ════════════════════════════════════════════════════════════
        // PUBLIC / PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>📦 Gets the current window size in pixels.</summary>
        Vec2D<int> Size { get; }

        /// <summary>⚙️ Gets a value indicating whether the window is running.</summary>
        bool IsOpen { get; }

        // ════════════════════════════════════════════════════════════
        // EVENTS
        // ════════════════════════════════════════════════════════════
        /// <summary>🚀 Fired once when the window has been initialized.</summary>
        event Action? Loaded;

        /// <summary>🔄 Fired every update cycle.</summary>
        event Action<double>? Updated;

        /// <summary>🎨 Fired every render cycle.</summary>
        event Action<double>? Rendered;

        /// <summary>⚠️ Fired when the window is requested to close.</summary>
        event Action? OnClose;

        /// <summary>📐 Fired when the window size changes.</summary>
        event Action<Vec2D<int>>? OnResize;

        // ════════════════════════════════════════════════════════════
        // LIFECYCLE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚀 Starts the main window loop (blocking call).
        /// </summary>
        /// <remarks>
        ///     Drives update and render cycles until the window is closed.
        /// </remarks>
        void Run();

        /// <summary>⚠️ Requests the window to close.</summary>
        void Close();

        /// <summary>📍 Centers the window on the primary display.</summary>
        void Center();

        // ════════════════════════════════════════════════════════════
        // NATIVE HANDLE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧩 Returns a backend-agnostic wrapper around the native window handle.
        /// </summary>
        /// <remarks>
        ///     Must only be called after <see cref="Loaded"/> has been fired.
        ///     The handle is invalid before initialization is complete.
        /// </remarks>
        /// <returns>Platform-specific native window handle abstraction.</returns>
        /// <exception cref="InvalidOperationException">
        ///     Thrown when the window is not yet initialized.
        /// </exception>
        INativeWindowHandle GetNativeHandle();

        // ════════════════════════════════════════════════════════════
        // INPUT BRIDGE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🎮 Creates an input context bound to this window instance.
        /// </summary>
        IWindowInputContext CreateInput();
    }
}
