using System;
using TKingEngine.Abstractions.Core.Event;
using TKingEngine.Abstractions.Infrastructure.Graphics.Backend;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Infrastructure.Windowing.Backend.Window.Handle;

namespace TKingEngine.Infrastructure.Graphics.Backend
{
    /// <summary>
    ///     ⚙️ Entry point for renderer backend construction.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <see cref="RendererBackendServices"/> is the single intentional seam
    ///         between <c>TKingEngine.Root</c> and <c>TKingEngine.Infrastructure</c>.
    ///     </para>
    ///
    ///     <para>
    ///         It builds a <see cref="RendererBackendContext"/> from deferred runtime
    ///         dependencies and returns a ready-to-use <see cref="IRendererBackendResolver"/>.
    ///     </para>
    ///
    ///     <para>
    ///         Layer: <c>TKingEngine.Infrastructure</c> (composition seam boundary).
    ///     </para>
    /// </remarks>
    public sealed class RendererBackendServices :
        IRendererBackendServices
    {
        // ════════════════════════════════════════════════════════════
        // BACKEND SERVICE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public IRendererBackendResolver CreateResolver(
            Func<INativeWindowHandle> windowHandleProvider,
            Func<IEventBus>           eventBusProvider,
            ILogger                   logger
            )
        {
            // ═══ Build renderer execution context
            var rendererContext =
                new RendererBackendContext(
                windowHandleProvider: windowHandleProvider,
                eventBusProvider:     eventBusProvider,
                logger:               logger
            );

            // ═══ Create backend resolver bound to the execution context
            IRendererBackendResolver resolver =
                new RendererBackendResolver(
                rendererContext,
                logger
            );

            return resolver;
        }
    }
}
