using System;

using TKingEngine.Abstractions.Infrastructure.Cursor.Backend;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Input.API;
using TKingEngine.Abstractions.Module.Window.InputContext;

namespace TKingEngine.Infrastructure.Cursor.Backend
{
    /// <summary>
    ///     ⚙️ Entry point for cursor backend construction.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <see cref="CursorBackendServices"/> is the single intentional seam
    ///         between <c>TKingEngine.Root</c> and <c>TKingEngine.Infrastructure</c>.
    ///     </para>
    ///
    ///     <para>
    ///         It builds a <see cref="CursorBackendContext"/> from runtime
    ///         dependencies and returns a ready-to-use <see cref="ICursorBackendResolver"/>.
    ///     </para>
    ///
    ///     <para>
    ///         Layer: <c>TKingEngine.Infrastructure</c> (composition seam boundary).
    ///     </para>
    /// </remarks>
    public sealed class CursorBackendServices
        : ICursorBackendServices
    {
        // ════════════════════════════════════════════════════════════
        // BACKEND SERVICE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public ICursorBackendResolver CreateResolver(
            IWindowInputContext windowInputContext,
            IInput              deltaControl,
            ILogger             logger
            )
        {
            // ═══ Build cursor execution context
            var cursorContext = new CursorBackendContext(
                windowInputContext,
                deltaControl,
                logger
            );

            // ═══ Create backend resolver bound to the execution context
            ICursorBackendResolver resolver =
                new CursorBackendResolver(
                    cursorContext,
                    logger
            );

            return resolver;
        }
    }
}
