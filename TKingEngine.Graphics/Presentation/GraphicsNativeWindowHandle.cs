namespace TKingEngine.Graphics.Presentation
{
    /// <summary>
    ///     Platform handle values required to create a presentation surface.
    /// </summary>
    internal readonly record struct GraphicsNativeWindowHandle(
        nint? Hwnd,
        nint? HInstance,
        nint? XDisplay,
        nint? XWindow,
        nint? WaylandDisplay,
        nint? WaylandSurface,
        nint? NSWindow
    );
}
