using Silk.NET.Core.Contexts;
using TKingEngine.Abstractions.Module.Window.Handle;

namespace TKingEngine.Infrastructure.Windowing.API.SilkNet.NativeHandle
{
    /// <summary>
    ///     🛠️ Platform handle adapter bridging Silk.NET native window resources to the engine abstractions.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         This adapter acts as the isolated low-level gateway for retrieving underlying OS-specific window handles 
    ///         (<c>HWND</c>, <c>XWindow</c>, <c>WaylandSurface</c>, <c>NSWindow</c>) from Silk.NET's native abstraction.
    ///     </para>
    ///     <para>
    ///         🔒 Internally Synchronized / Platform-Isolated:
    ///         This component is the dedicated adapter within the infrastructure layer that reads platform fields from 
    ///         <c>Silk.NET.Windowing.INativeWindow</c>. Upper layers consume strictly the backend-agnostic <see cref="INativeWindowHandle"/>.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related contracts:</i>
    ///         <seealso cref="INativeWindowHandle"/>
    ///     </para>
    /// </remarks>
    internal sealed class SilkNetNativeWindowHandle : INativeWindowHandle
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🛠️ <i>Underlying Silk.NET native window context wrapper.</i></summary>
        private readonly INativeWindow native;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="SilkNetNativeWindowHandle"/> class.
        /// </summary>
        /// <remarks>
        ///     Wraps the native window context exposed by Silk.NET after the windowing surface has completed initialization.
        /// </remarks>
        /// <param name="native">🛠️ <i>The native window handle instance provided by Silk.NET.</i></param>
        internal SilkNetNativeWindowHandle(INativeWindow native)
        {
            this.native = native;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // INativeWindowHandle – Windows (Win32)
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public nint? Hwnd      => (nint?)native.Win32?.Hwnd;

        /// <inheritdoc />
        public nint? HInstance => (nint?)native.Win32?.HInstance;

        // ════════════════════════════════════════════════════════════════════════════════
        // INativeWindowHandle – Linux (X11)
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public nint? Display => (nint?)native.X11?.Display ?? 0;

        /// <inheritdoc />
        public nint? XWindow => (nint?)native.X11?.Window  ?? 0;

        // ════════════════════════════════════════════════════════════════════════════════
        // INativeWindowHandle – Linux (Wayland)
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public nint? WaylandDisplay => (nint?)native.Wayland?.Display ?? 0;

        /// <inheritdoc />
        public nint? WaylandSurface => (nint?)native.Wayland?.Surface ?? 0;

        // ════════════════════════════════════════════════════════════════════════════════
        // INativeWindowHandle – macOS (Cocoa)
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public nint? NSWindow => (nint?)native.Cocoa ?? 0;
    }
}
