using TKingEngine.API.Module.Window;
using TKingEngine.Internal.Window.Context.Handle;
using TKingEngine.Mathematics.Albredo.Vector2;

namespace TKingEngine.Internal.Window.Platform
{
    /// <summary>Backend-neutral operations required to apply a window presentation mode.</summary>
    internal interface IWindowPlatform
    {
        /// <summary>Captures the state that must be restored when leaving a windowed mode.</summary>
        WindowedWindowState CaptureWindowedState();

        /// <summary>Gets the existing platform-neutral native handle for this window.</summary>
        INativeWindowHandle GetNativeHandle();

        /// <summary>Applies a presentation mode without exposing native APIs to the window device.</summary>
        void ApplyMode(
            WindowMode mode,
            WindowedWindowState windowedState,
            bool resizable);

        /// <summary>Reapplies current monitor bounds when this window's borderless monitor or geometry changed.</summary>
        /// <returns><see langword="true"/> when a native bounds update was requested.</returns>
        bool RefreshBorderlessBounds();

        /// <summary>Centers this window on its currently associated monitor.</summary>
        bool TryCenter();
    }

    /// <summary>Runtime windowed geometry retained across non-windowed mode transitions.</summary>
    internal sealed record WindowedWindowState(
        Vec2I<int> Position,
        Vec2I<int> Size);

    /// <summary>Per-window identity data for the monitor currently used by BorderlessFullscreen.</summary>
    internal sealed record WindowPlatformMonitor(
        Vec2I<int> BoundsOrigin,
        Vec2I<int> BoundsSize);
}
