using TKingEngine.Internal.Window;
using TKingEngine.Internal.Window.Context.Handle;
using TKingEngine.Internal.Window.Context.InputContext;

namespace TKingEngine.Modules.Window.Context
{
    internal sealed class WindowContext : IWindowContext
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly IWindowContext context;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public WindowContext(IWindowContext context)
        {
            this.context = context;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // NATIVE HANDLE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔌 Retrieves the platform-specific native window handle from the underlying window implementation.
        /// </summary>
        /// <remarks>
        ///     Delegates execution to <see cref="Abstractions.Module.Window.API.IWindow.GetNativeHandle"/>. Access must only occur after the window has finished initialization.
        /// </remarks>
        /// <returns>An <see cref="INativeWindowHandle"/> containing native window pointers for graphics API context setup.</returns>
        /// <exception cref="InvalidOperationException">
        ///     Thrown when called before the underlying window system has completed initialization.
        /// </exception>
        public INativeWindowHandle GetNativeHandle()
            => context.GetNativeHandle();

        // ════════════════════════════════════════════════════════════════════════════════
        // CREATE INPUT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🎮 Creates an input context associated with the underlying window implementation.</summary>
        public IWindowInputContext GetInput()
            => context.GetInput();

    }
}
