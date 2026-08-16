using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Window.InputContext;

using TKingEngine.API.Input;

using TKingEngine.Infrastructure.Cursor.Backend.Context;
using TKingEngine.Infrastructure.Cursor.Backend.Resolver;

using TKingEngine.Internal.Cursor.Backend;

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
            IWindowInputContext windowInputContext,
            IMouseDeltaControl  deltaControl,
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
