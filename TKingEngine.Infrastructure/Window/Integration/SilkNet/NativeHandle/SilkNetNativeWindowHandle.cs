using Silk.NET.Core.Contexts;

using TKingEngine.Internal.Window.Context.Handle;

namespace TKingEngine.Infrastructure.Window.Integration.SilkNet.NativeHandle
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
        private readonly INativeWindow _native;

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
            this._native = native;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // NATIVE WINDOW HANDLE PROPERTIES FOR WINDOWS (WIN32)
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public nint? Hwnd      => (nint?)_native.Win32?.Hwnd;

        /// <inheritdoc />
        public nint? HInstance => (nint?)_native.Win32?.HInstance;

        // ════════════════════════════════════════════════════════════════════════════════
        // NATIVE WINDOW HANDLE PROPERTIES FOR LINUX (X11)
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public nint? Display => _native.X11 is { } x11 ? (nint)x11.Display : null;

        /// <inheritdoc />
        public nint? XWindow => _native.X11 is { } x11 ? (nint)x11.Window : null;

        // ════════════════════════════════════════════════════════════════════════════════
        // NATIVE WINDOW HANDLE PROPERTIES FOR LINUX (WAYLAND)
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public nint? WaylandDisplay => _native.Wayland is { } wayland ? (nint)wayland.Display : null;

        /// <inheritdoc />
        public nint? WaylandSurface => _native.Wayland is { } wayland ? (nint)wayland.Surface : null;

        // ════════════════════════════════════════════════════════════════════════════════
        // NATIVE WINDOW HANDLE PROPERTIES FOR MACOS (COCOA)
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public nint? NSWindow => _native.Cocoa is { } cocoa ? (nint)cocoa : null;
    }
}
