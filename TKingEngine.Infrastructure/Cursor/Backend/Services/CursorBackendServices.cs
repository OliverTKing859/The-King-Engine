using System;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Module.Input;

using TKingEngine.Infrastructure.Cursor.Backend.Context;
using TKingEngine.Infrastructure.Cursor.Backend.Resolver;

using TKingEngine.Internal.Cursor.Backend;
using TKingEngine.Internal.Window;

namespace TKingEngine.Infrastructure.Cursor.Backend.Services
{
    /// <summary>
    ///     🧷 Provides the concrete service implementation for creating cursor backend resolvers.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         🏗️ Creates the cursor backend construction context from the supplied runtime dependencies
    ///         and uses it to construct a <see cref="CursorBackendResolver"/>.
    ///     </para>
    ///
    ///     <para>
    ///         The service encapsulates the construction of both the
    ///         <see cref="CursorBackendContext"/> and the corresponding
    ///         <see cref="ICursorBackendResolver"/>.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="ICursorBackendServices"/>
    ///         <seealso cref="CursorBackendContext"/>
    ///         <seealso cref="CursorBackendResolver"/>
    ///     </para>
    /// </remarks>
    internal sealed class CursorBackendServices : ICursorBackendServices
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // BACKEND SERVICE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public ICursorBackendResolver CreateResolver(
            IWindowContext     windowContext,
            IMouseDeltaControl deltaControl,
            ILogger            logger
            )
        {
            ArgumentNullException.ThrowIfNull(windowContext);
            ArgumentNullException.ThrowIfNull(deltaControl);
            ArgumentNullException.ThrowIfNull(logger);

            // ═══ Build cursor execution context
            var cursorContext = new CursorBackendContext(
                windowContext,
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
