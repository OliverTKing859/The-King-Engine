using TKingEngine.Abstractions.Core.Event;
using TKingEngine.Abstractions.Infrastructure.Graphics.Backend;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Window.Handle;

namespace TKingEngine.Infrastructure.Graphics.Backend
{
    /// <summary>
    ///     🧱 Composition service responsible for constructing renderer backend infrastructure.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Acts as the concrete composition seam between engine root wiring and infrastructure rendering backends.
    ///     </para>
    ///     <para>
    ///         ⚙️ <i>Responsibility:</i>
    ///         Encapsulates the creation of <see cref="RendererBackendContext"/> and binds it directly to a new
    ///         <see cref="RendererBackendResolver"/> instance.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="IRendererBackendServices"/>
    ///         <seealso cref="RendererBackendContext"/>
    ///         <seealso cref="RendererBackendResolver"/>
    ///     </para>
    /// </remarks>
    public sealed class RendererBackendServices : IRendererBackendServices
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // BACKEND SERVICE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public IRendererBackendResolver CreateResolver(
            INativeWindowHandle windowHandle,
            IEventBus           eventBus,
            ILogger             logger
            )
        {
            // ═══ Build renderer execution context
            var rendererContext =
                new RendererBackendContext(
                windowHandle: windowHandle,
                eventBus:     eventBus,
                logger:       logger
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
