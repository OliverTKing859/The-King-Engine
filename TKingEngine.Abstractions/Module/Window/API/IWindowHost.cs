using TKingEngine.Mathematics.Albredo.Vector2;

namespace TKingEngine.Abstractions.Module.Window.API
{
    /// <summary>
    ///     🤝 Fundamental contract defining execution loop control, window metrics, and lifecycle events.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <see cref="IWindowHost"/> exposes essential runtime metrics, blocking loop initiation, and frame dispatch events.
    ///     </para>
    ///     <para>
    ///         It provides a lightweight interface for modules requiring lifecycle signaling and timing updates without access to low-level native handles.
    ///     </para>
    /// </remarks>
    public interface IWindowHost
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 Gets the current width and height of the window in pixels.</summary>
        Vec2I<int> Size { get; }

        /// <summary>🚩 Gets a value indicating whether the window is currently open and running.</summary>
        bool IsOpen     { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚀 Starts the main window execution loop. Implementations typically block until the window closes.
        /// </summary>
        /// <remarks>
        ///     Continuously processes operating system event queues, triggering update and render ticks.
        /// </remarks>
        void Run();
        /// <summary>🧹 Requests the window to initiate its shutdown and close sequence.</summary>
        void Close();
        /// <summary>🧭 Positions the window at the center of the primary display monitor.</summary>
        void Center();

        // ════════════════════════════════════════════════════════════════════════════════
        // EVENTS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🟢 Raised once when window creation and underlying context initialization are complete.</summary>
        event Action?             Loaded;
        /// <summary>🔄 Raised during each frame update tick, providing elapsed delta time in seconds.</summary>
        event Action<double>?     Updated;
        /// <summary>🖥️ Raised during each frame render tick, providing elapsed delta time in seconds.</summary>
        event Action<double>?     Rendered;
        /// <summary>⚠️ Raised when the native window receives a request to close.</summary>
        event Action?             OnClose;
        /// <summary>🪟 Raised when window dimensions change, delivering updated pixel dimensions.</summary>
        event Action<Vec2I<int>>? OnResize;
    }
}
