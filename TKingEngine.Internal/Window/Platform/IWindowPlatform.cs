using TKingEngine.Internal.Window.Context.Handle;

namespace TKingEngine.Internal.Window.Platform
{
    /// <summary>Technical native operations required by the window engine.</summary>
    /// <remarks>This contract contains capabilities, not TKE mode semantics.</remarks>
    public interface IWindowPlatform
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PLATFORM OPERATIONS
        // ════════════════════════════════════════════════════════════════════════════════
        WindowBounds GetBounds();
        INativeWindowHandle GetNativeHandle();
        void SetBounds(WindowBounds bounds);
        void SetDecorated(bool decorated);
        void SetResizable(bool resizable);
        void SetFullscreen(bool fullscreen);
        void SetMonitorBounds();
        bool TryCenter();
    }
}
