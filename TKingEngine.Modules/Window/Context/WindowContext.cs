using TKingEngine.Internal.Window;
using TKingEngine.Internal.Window.Context.Handle;
using TKingEngine.Internal.Window.Context.InputContext;

namespace TKingEngine.Modules.Window.Context
{
    /// <summary>
    ///     🧩 Provides the module-level implementation of the window context contract.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <see cref="WindowContext"/> wraps an existing <see cref="IWindowContext"/>
    ///         implementation and forwards window context operations to it.
    ///     </para>
    ///     <para>
    ///         🔗 The wrapped context remains the source of the native window handle and
    ///         window-associated input context.
    ///     </para>
    /// </remarks>
    internal sealed class WindowContext : IWindowContext
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔗 The underlying window context used to provide window context operations.
        /// </summary>
        private readonly IWindowContext context;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🏗️ Initializes a new instance of the <see cref="WindowContext"/> class.
        /// </summary>
        /// <param name="context">
        ///     The underlying window context to wrap.
        /// </param>
        public WindowContext(IWindowContext context)
        {
            ArgumentNullException.ThrowIfNull(context);

            this.context = context;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // NATIVE HANDLE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔌 Retrieves the native handle from the underlying window context.
        /// </summary>
        /// <returns>
        ///     An <see cref="INativeWindowHandle"/> representing the native window handle.
        /// </returns>
        /// <exception cref="InvalidOperationException">
        ///     Thrown when the underlying window context cannot provide a native window handle
        ///     because the window has not been initialized.
        /// </exception>
        public INativeWindowHandle GetNativeHandle()
            => context.GetNativeHandle();

        // ════════════════════════════════════════════════════════════════════════════════
        // CREATE INPUT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🎮 Retrieves the input context from the underlying window context.
        /// </summary>
        /// <returns>
        ///     An <see cref="IWindowInputContext"/> associated with the underlying window.
        /// </returns>
        public IWindowInputContext GetInput()
            => context.GetInput();

    }
}
