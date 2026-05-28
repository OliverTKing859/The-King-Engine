namespace TKingEngine.Core.Window.Handle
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

        nint Display { get; }
        nint XWindow { get; }
        nint WaylandDisplay { get; }
        nint WaylandSurface { get; }
        nint NSWindow { get; }
    }
}
