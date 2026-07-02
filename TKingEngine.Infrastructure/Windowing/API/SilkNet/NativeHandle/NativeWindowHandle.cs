using Silk.NET.Core.Contexts;
using TKingEngine.Abstractions.Infrastructure.Windowing.Backend.Window.Handle;

namespace TKingEngine.Infrastructure.Windowing.API.SilkNet.NativeHandle
{
    /// <summary>
    /// Adapts a Silk.NET <see cref="INativeWindow"/> to the engine's
    /// backend-agnostic <see cref="INativeWindowHandle"/> contract.
    /// </summary>
    /// <remarks>
    /// This adapter is the only place in the codebase that reads
    /// <c>Silk.NET.Windowing.INativeWindow</c> platform fields.
    /// All other layers (Root, Modules, Abstractions) see only <see cref="INativeWindowHandle"/>.
    /// </remarks>
    internal sealed class NativeWindowHandle : INativeWindowHandle
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Native Windowing
        private readonly INativeWindow native;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Wraps the native window provided by Silk.NET after the window has been loaded.
        /// </summary>
        /// <param name="native">
        /// The <see cref="INativeWindow"/> exposed by <c>Silk.NET.Windowing.IWindow.Native</c>.
        /// Must not be <see langword="null"/>.
        /// </param>
        internal NativeWindowHandle(INativeWindow native)
        {
            this.native = native;
        }

        // ════════════════════════════════════════════════════════════
        // INativeWindowHandle – Windows (Win32)
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public nint? Hwnd      => (nint?)native.Win32?.Hwnd;

        /// <inheritdoc />
        public nint? HInstance => (nint?)native.Win32?.HInstance;

        // ════════════════════════════════════════════════════════════
        // INativeWindowHandle – Linux (X11)
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public nint? Display => (nint?)native.X11?.Display ?? 0;

        /// <inheritdoc />
        public nint? XWindow => (nint?)native.X11?.Window  ?? 0;

        // ════════════════════════════════════════════════════════════
        // INativeWindowHandle – Linux (Wayland)
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public nint? WaylandDisplay => (nint?)native.Wayland?.Display ?? 0;

        /// <inheritdoc />
        public nint? WaylandSurface => (nint?)native.Wayland?.Surface ?? 0;

        // ════════════════════════════════════════════════════════════
        // INativeWindowHandle – macOS (Cocoa)
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public nint? NSWindow => (nint?)native.Cocoa ?? 0;
    }
}
