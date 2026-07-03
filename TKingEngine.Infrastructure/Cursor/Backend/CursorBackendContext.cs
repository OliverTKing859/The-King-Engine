using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Input.API;
using TKingEngine.Abstractions.Module.Window.InputContext;

namespace TKingEngine.Infrastructure.Cursor.Backend
{
    /// <summary>
    ///     ⚙️ Deferred construction context for initializing a cursor backend.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Captures all required dependencies for cursor backend creation
    ///         during the engine Activate phase.
    ///     </para>
    ///
    ///     <para>
    ///         Both the window input context and the delta control are provided
    ///         via deferred delegates, as they are not valid until the window
    ///         and input systems have completed loading.
    ///     </para>
    ///
    ///     <para>
    ///         Layer: <c>TKingEngine.Infrastructure</c> — bridge between core engine
    ///         composition and platform-specific cursor backends.
    ///     </para>
    /// </remarks>
    public sealed class CursorBackendContext
    {
        // ════════════════════════════════════════════════════════════
        // PUBLIC / PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>🪟 Deferred native window input context provider.</summary>
        public IWindowInputContext InputContext { get; }

        /// <summary>🎯 Deferred delta control provider from input backend.</summary>
        public IInput              DeltaControl { get; }

        /// <summary>🧠 Shared engine logger for diagnostics and backend tracing.</summary>
        public ILogger             Logger { get; }

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        public CursorBackendContext(
            IWindowInputContext inputContext,
            IInput              deltaControl,
            ILogger             logger
            )
        {
            InputContext = inputContext;
            DeltaControl = deltaControl;
            Logger       = logger;
        }
    }
}
