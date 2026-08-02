/*
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Modules.Window.Facade;

namespace TKingEngine.Modules.Window
{
    /// <summary>
    ///     🧠 <b>Stateful manager</b> responsible for controlling and coordinating the operational <b>window subsystem</b>.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The <b>window manager</b> acts as an intermediate orchestrator between the high-level engine loop
    ///         and the underlying <see cref="WindowFacade"/>, ensuring proper handling of display lifecycle state
    ///         and logging diagnostics.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="WindowFacade"/>
    ///         <seealso cref="ILogger"/>
    ///     </para>
    /// </remarks>
    public sealed class WindowManager
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console logger service for diagnostic reporting.</i></summary>
        private readonly ILogger      logger;
        
        /// <summary>🪟 <i>Unified facade accessing lower-level window subsystem operations.</i></summary>
        private readonly WindowFacade window;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="WindowManager"/> class with required logging and window instances.
        /// </summary>
        /// <param name="logger">🖨️ <i>Diagnostic logger instance used for window state reporting.</i></param>
        /// <param name="window">🪟 <i>Target window facade instance managed by this controller.</i></param>
        public WindowManager(
            ILogger      logger,
            WindowFacade window
            )
        {
            this.logger = logger;
            this.window = window;
        }
    }
}
*/

/* ============================================================================
 * FUTURE
 * ============================================================================
 * This manager is intentionally left unused for now.
 * 
 * The WindowFacade currently provides all required functionality through simple
 * delegation to the active backend implementation.
 * 
 * The WindowManager will become responsible once window-specific orchestration
 * or state management is required, such as:
 * 
 * • Fullscreen / Borderless switching
 * • Window state persistence (size, position, maximized)
 * • DPI and monitor handling
 * • Multi -window coordination
 * • Window lifecycle orchestration
 * • Centralised logging and diagnostics
 * • Combining behaviour across multiple window-related services
 * 
 * Until such functionality exists, the engine communicates directly with
 * WindowFacade to avoid introducing unnecessary abstraction.
 * 
 */