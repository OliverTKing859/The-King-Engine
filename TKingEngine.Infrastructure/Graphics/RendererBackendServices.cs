using System;

using TKingEngine.Abstractions.Core.Event;
using TKingEngine.Abstractions.Infrastructure.Graphics.Backend;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Window.Handle;

namespace TKingEngine.Infrastructure.Graphics
{
    /// <summary>
    ///     ⚙️ Resolves a concrete rendering backend from abstract graphics settings.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <see cref="RendererBackendResolver"/> is the single intentional seam
    ///         between <c>TKingEngine.Modules.Graphic</c> and
    ///         <c>TKingEngine.Infrastructure</c>.
    ///     </para>
    ///
    ///     <para>
    ///         It maps <see cref="GraphicsBackendSettings"/> to a concrete
    ///         <see cref="IRendererBackendFactory"/> implementation and produces a fully
    ///         wired <see cref="IRendererBackend"/>.
    ///     </para>
    ///
    ///     <para>
    ///         All construction-time dependencies (window handle, event bus, logger)
    ///         are provided via <see cref="RendererBackendContext"/> and resolved lazily
    ///         during the Activate phase.
    ///     </para>
    ///
    ///     <para>
    ///         Layer: <c>TKingEngine.Infrastructure</c> (composition seam boundary).
    ///     </para>
    /// </remarks>
    public sealed class RendererBackendServices : IRendererBackendServices
    {
        // ════════════════════════════════════════════════════════════
        // FACTORY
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
