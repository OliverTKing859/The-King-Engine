using TKingEngine.Abstractions.Module.Window.Handle;
using TKingEngine.Abstractions.Module.Window.InputContext;

namespace TKingEngine.Abstractions.Module.Window.API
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
    public interface IWindow :
        IWindowHost
    {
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
