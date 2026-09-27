using TKingEngine.Internal.Window.Context.Handle;
using TKingEngine.Mathematics.Albredo.Vector2;

namespace TKingEngine.Internal.Window.Platform
{
    /// <summary>Technical native operations required by the window engine.</summary>
    /// <remarks>This contract contains capabilities, not TKE mode semantics.</remarks>
    internal interface IWindowPlatform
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

    /// <summary>Platform-neutral window geometry returned by Infrastructure.</summary>
    internal sealed record WindowBounds(Vec2I<int> Position, Vec2I<int> Size);
}
