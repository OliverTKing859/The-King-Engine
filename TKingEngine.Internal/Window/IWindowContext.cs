using TKingEngine.API.Module.Window;

using TKingEngine.Internal.Window.Context.Handle;
using TKingEngine.Internal.Window.Context.InputContext;

namespace TKingEngine.Internal.Window
{
    /// <summary>
    ///     🤝 Defines the complete window context contract for accessing window capabilities,
    ///     native window handles, and window-associated input contexts.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <see cref="IWindowContext"/> extends <see cref="IWindow"/> with access to the
    ///         native window handle and the input context associated with the window.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="IWindow"/>
    ///         <seealso cref="INativeWindowHandle"/>
    ///         <seealso cref="IWindowInputContext"/>
    ///     </para>
    /// </remarks>
    internal interface IWindowContext
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // NATIVE HANDLE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔌 Retrieves the native handle associated with the window.
        /// </summary>
        /// <remarks>
        ///     The returned handle provides access to the native window pointers required
        ///     for platform-specific integrations.
        /// </remarks>
        /// <returns>
        ///     An <see cref="INativeWindowHandle"/> representing the native window handle.
        /// </returns>
        /// <exception cref="InvalidOperationException">
        ///     Thrown when the native window has not been initialized and its native handle
        ///     is therefore not available.
        /// </exception>
        INativeWindowHandle GetNativeHandle();

        // ════════════════════════════════════════════════════════════════════════════════
        // INPUT BRIDGE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🎮 Retrieves the input context associated with the window.
        /// </summary>
        /// <returns>
        ///     An <see cref="IWindowInputContext"/> associated with this window.
        /// </returns>
        IWindowInputContext GetInput();
    }
}
