using TKingEngine.Abstractions.Infrastructure.Cursor.Backend;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Input.API;
using TKingEngine.Abstractions.Module.Window.InputContext;

namespace TKingEngine.Infrastructure.Cursor.Backend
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
    public sealed class CursorBackendServices : ICursorBackendServices
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // BACKEND SERVICE
        // ════════════════════════════════════════════════════════════════════════════════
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
