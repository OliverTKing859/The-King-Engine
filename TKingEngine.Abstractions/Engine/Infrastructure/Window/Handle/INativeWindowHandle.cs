namespace TKingEngine.Core.Window.Handle
{
    public interface INativeWindowHandle
    {
        nint? Hwnd { get; }
        nint? Display { get; }
        nint? XWindow { get; }
        nint? WaylandDisplay { get; }
        nint? WaylandSurface { get; }
        nint? NSWindow { get; }
    }
}
