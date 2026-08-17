using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Module.Input;
using TKingEngine.Infrastructure.Cursor.Backend.Context;
using TKingEngine.Infrastructure.Cursor.Backend.Resolver;

using TKingEngine.Internal.Cursor.Backend;
using TKingEngine.Internal.Window;

namespace TKingEngine.Infrastructure.Cursor.Backend.Services
{
    /// <summary>
    ///     🧷 Entry-point service implementation for creating cursor backend resolvers.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Factory entry point for creating cursor backend resolvers <see cref="CursorBackendResolver"/> .
    ///         And wrapping required runtime handles into a <see cref="CursorBackendContext"/>.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="ICursorBackendServices"/>
    ///         <seealso cref="CursorBackendResolver"/>
    ///         <seealso cref="CursorBackendContext"/>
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
