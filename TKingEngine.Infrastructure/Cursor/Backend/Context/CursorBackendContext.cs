using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Module.Input;

using TKingEngine.Internal.Window;

namespace TKingEngine.Infrastructure.Cursor.Backend.Context
{
    /// <summary>
    ///     📒 Runtime context containing the dependencies required to construct a cursor backend.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         🧩 Provides the runtime dependencies required by a concrete cursor backend
    ///         during its construction.
    ///     </para>
    ///
    ///     <para>
    ///         The context exposes the <see cref="IWindowContext"/> used by the cursor backend,
    ///         the <see cref="IMouseDeltaControl"/> responsible for mouse delta reset control,
    ///         and the shared <see cref="ILogger"/> used for backend diagnostics.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="IWindowContext"/>
    ///         <seealso cref="IMouseDeltaControl"/>
    ///         <seealso cref="ILogger"/>
    ///     </para>
    /// </remarks>
    internal sealed class CursorBackendContext
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🪟 Window context used by the cursor backend.</summary>
        public IWindowContext      WindowContext { get; }

        /// <summary>🖱️ Controller used to reset mouse input delta.</summary>
        public IMouseDeltaControl  DeltaControl { get; }

        /// <summary>🖨️ Shared engine logger used for backend diagnostics.</summary>
        public ILogger             Logger { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="CursorBackendContext"/> class.
        /// </summary>
        /// <param name="windowContext">🪟 <i>Window context required by the cursor backend.</i></param>
        /// <param name="deltaControl">🖱️ <i>Controller used to reset mouse input delta.</i></param>
        /// <param name="logger">🖨️ <i>Shared logger used for backend diagnostics.</i></param>
        public CursorBackendContext(
            IWindowContext     windowContext,
            IMouseDeltaControl deltaControl,
            ILogger            logger
            )
        {
            WindowContext = windowContext;
            DeltaControl  = deltaControl;
            Logger        = logger;
        }
    }
}
