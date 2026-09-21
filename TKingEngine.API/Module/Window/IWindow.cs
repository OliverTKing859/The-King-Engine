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

        /// <summary>Gets whether the window currently owns input focus.</summary>
        bool IsFocused { get; }

        /// <summary>Gets whether the window currently has a zero-sized/minimized client area.</summary>
        bool IsMinimized { get; }

    }
}
