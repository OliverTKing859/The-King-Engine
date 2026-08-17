using TKingEngine.API.Module.Window;
using TKingEngine.Internal.Window.Context.Handle;
using TKingEngine.Internal.Window.Context.InputContext;

namespace TKingEngine.Internal.Window
{
    /// <summary>
    ///     🤝 Core contract defining full platform window capabilities within the engine abstractions layer.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <see cref="IWindowContext"/> extends <see cref="IWindow"/> to provide native OS handle access
    ///         and input context creation capability.
    ///     </para>
    ///     <para>
    ///         It defines the primary abstraction used by engine systems to interact with platform window implementations, native handles, and input context creation.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="IWindow"/>
    ///         <seealso cref="INativeWindowHandle"/>
    ///         <seealso cref="IWindowInputContext"/>
    ///     </para>
    /// </remarks>
    public interface IWindowContext
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // NATIVE HANDLE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔌 Retrieves a platform-agnostic handle wrapper containing native OS window pointers.
        /// </summary>
        /// <remarks>
        ///     Must only be invoked after window initialization is complete and <see cref="IWindow.Loaded"/> has fired.
        /// </remarks>
        /// <returns>An <see cref="INativeWindowHandle"/> wrapping native OS window pointers.</returns>
        /// <exception cref="InvalidOperationException">
        ///     Implementations should throw an <see cref="InvalidOperationException"/>
        ///     if the native window has not yet been fully initialized.
        /// </exception>
        INativeWindowHandle GetNativeHandle();

        // ════════════════════════════════════════════════════════════════════════════════
        // INPUT BRIDGE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🎮 Provides an input context associated with this window.
        /// </summary>
        IWindowInputContext GetInput();
    }
}
