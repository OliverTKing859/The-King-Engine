using TKingEngine.Abstractions.Core.Mathematics;

namespace TKingEngine.Abstractions.Module.Window.API
{
    public interface IWindowHost
    {
        // ════════════════════════════════════════════════════════════
        // PUBLIC / PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>📦 Gets the current window size in pixels.</summary>
        Vec2D<int> Size { get; }

        /// <summary>⚙️ Gets a value indicating whether the window is running.</summary>
        bool IsOpen { get; }

        // ════════════════════════════════════════════════════════════
        // LIFECYCLE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚀 Starts the main window loop (blocking call).
        /// </summary>
        /// <remarks>
        ///     Drives update and render cycles until the window is closed.
        /// </remarks>
        void Run();

        /// <summary>⚠️ Requests the window to close.</summary>
        void Close();

        /// <summary>📍 Centers the window on the primary display.</summary>
        void Center();

        // ════════════════════════════════════════════════════════════
        // EVENTS
        // ════════════════════════════════════════════════════════════
        /// <summary>🚀 Fired once when the window has been initialized.</summary>
        event Action? Loaded;

        /// <summary>🔄 Fired every update cycle.</summary>
        event Action<double>? Updated;

        /// <summary>🎨 Fired every render cycle.</summary>
        event Action<double>? Rendered;

        /// <summary>⚠️ Fired when the window is requested to close.</summary>
        event Action? OnClose;

        /// <summary>📐 Fired when the window size changes.</summary>
        event Action<Vec2D<int>>? OnResize;
    }
}
