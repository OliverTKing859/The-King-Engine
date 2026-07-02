namespace TKingEngine.Abstractions.Infrastructure.Windowing.Backend.Window.Handle
{
    /// <summary>
    /// Represents a platform-specific native window handle.
    /// Used by graphics backends to create API surfaces without depending on windowing implementations.
    /// </summary>
    public interface INativeWindowHandle
    {
        /// <summary>
        /// Gets the Win32 HWND handle on Windows platforms.
        /// </summary>
        nint? Hwnd { get; }

        /// <summary>
        /// Gets the Win32 HINSTANCE module handle on Windows platforms.
        /// </summary>
        nint? HInstance { get; }

        /// <summary>
        /// Gets the X11 Display pointer on Linux platforms.
        /// </summary>
        nint? Display { get; }

        /// <summary>
        /// Gets the X11 Window ID on Linux platforms.
        /// </summary>
        nint? XWindow { get; }

        /// <summary>
        /// Gets the Wayland wl_display pointer on Linux platforms.
        /// </summary>
        nint? WaylandDisplay { get; }

        /// <summary>
        /// Gets the Wayland wl_surface pointer on Linux platforms.
        /// </summary>
        nint? WaylandSurface { get; }

        /// <summary>
        /// Gets the Cocoa NSWindow pointer on macOS platforms.
        /// </summary>
        nint? NSWindow { get; }
    }
}
