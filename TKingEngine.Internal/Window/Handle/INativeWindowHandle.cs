namespace TKingEngine.Internal.Window.Context.Handle
{
    /// <summary>
    ///     🤝 Abstraction exposing platform-specific native window handles required by graphics backends.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <see cref="INativeWindowHandle"/> enables low-level graphics backends (e.g., Vulkan, OpenGL, DirectX)
    ///         to initialize rendering surfaces without direct dependency on platform windowing libraries.
    ///     </para>
    ///     <para>
    ///         Implementations should return <see langword="null"/> for pointer types that are not applicable on the active platform.
    ///     </para>
    /// </remarks>
    public interface INativeWindowHandle
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // NATIVE HANDLES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📒 Gets the Win32 window handle (HWND) on Windows platforms.</summary>
        nint? Hwnd           { get; }

        /// <summary>📒 Gets the Win32 module instance handle (HINSTANCE) on Windows platforms.</summary>
        nint? HInstance      { get; }

        /// <summary>📒 Gets the X11 Display connection pointer on Linux platforms.</summary>
        nint? Display        { get; }

        /// <summary>📒 Gets the X11 Window identifier on Linux platforms.</summary>
        nint? XWindow        { get; }

        /// <summary>📒 Gets the Wayland display connection pointer on Linux platforms.</summary>
        nint? WaylandDisplay { get; }

        /// <summary>📒 Gets the Wayland surface pointer on Linux platforms.</summary>
        nint? WaylandSurface { get; }

        /// <summary>📒 Gets the Cocoa NSWindow pointer on macOS platforms.</summary>
        nint? NSWindow       { get; }
    }
}
