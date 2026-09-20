using TKingEngine.Mathematics.Albredo.Vector2;

namespace TKingEngine.API.Module.Window
{
    /// <summary>Game-facing commands and presentation data for one window.</summary>
    public interface IWindow
    {
        /// <summary>Gets the current logical window size in pixels.</summary>
        /// <remarks>
        ///     This is the game-facing size used by UI, layout and viewport logic.
        ///     Framebuffer and swapchain extents remain internal graphics concerns.
        /// </remarks>
        Vec2I<int> Size { get; }

        /// <summary>Gets the requested presentation mode.</summary>
        WindowMode Mode { get; }

        /// <summary>Requests a presentation mode change.</summary>
        /// <remarks>
        ///     The engine owns validation, transition, baseline restoration and native
        ///     application of the requested mode.
        /// </remarks>
        void SetMode(WindowMode mode);

        /// <summary>Requests that the window be closed.</summary>
        void Close();

        /// <summary>Requests that the window be centered on its associated display.</summary>
        void Center();
    }
}
