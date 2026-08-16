using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Window.InputContext;

using TKingEngine.API.Input;

using TKingEngine.Internal.Input;

namespace TKingEngine.Infrastructure.Cursor.Backend.Context
{
    /// <summary>
    ///     📦 Runtime context containing dependencies required for cursor backend construction.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Captures all essential execution context elements required to instantiate a concrete
    ///         cursor backend during the engine activation phase.
    ///     </para>
    ///     <para>
    ///         Stores runtime handles required during backend construction.
    ///         The contained services may themselves expose deferred behavior,
    ///         but this context performs no lazy resolution.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="IWindowInputContext"/>
    ///         <seealso cref="IInput"/>
    ///         <seealso cref="ILogger"/>
    ///     </para>
    /// </remarks>
    internal sealed class CursorBackendContext
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🪟 Native window input context handle.</summary>
        public IWindowInputContext InputContext { get; }

        /// <summary>🖱️ Input delta reset control handle.</summary>
        public IMouseDeltaControl  DeltaControl { get; }

        /// <summary>🖨️ Shared engine logger instance.</summary>
        public ILogger             Logger { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="CursorBackendContext"/> class.
        /// </summary>
        /// <param name="inputContext">🪟 <i>Native window input context provider.</i></param>
        /// <param name="deltaControl">🖱️ <i>Input backend delta reset controller.</i></param>
        /// <param name="logger">🖨️ <i>Logger used for backend diagnostics and tracing.</i></param>
        public CursorBackendContext(
            IWindowInputContext inputContext,
            IMouseDeltaControl  deltaControl,
            ILogger             logger
            )
        {
            InputContext = inputContext;
            DeltaControl = deltaControl;
            Logger       = logger;
        }
    }
}
