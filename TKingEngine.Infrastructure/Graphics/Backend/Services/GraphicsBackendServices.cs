using TKingEngine.API.Core.Event;
using TKingEngine.API.Infrastructure.Logger;

using TKingEngine.Infrastructure.Graphics.Backend.Context;
using TKingEngine.Infrastructure.Graphics.Backend.Resolver;

using TKingEngine.Internal.Window;

namespace TKingEngine.Infrastructure.Graphics.Backend.Services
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
    ///         Encapsulates the creation of <see cref="GraphicsBackendContext"/> and binds it directly to a new
    ///         <see cref="GraphicsBackendResolver"/> instance.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="IGraphicsBackendServices"/>
    ///         <seealso cref="GraphicsBackendContext"/>
    ///         <seealso cref="GraphicsBackendResolver"/>
    ///     </para>
    /// </remarks>
    internal sealed class GraphicsBackendServices : IGraphicsBackendServices
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // BACKEND SERVICE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        /// 
        /// </summary>
        /// <param name="windowContext"></param>
        /// <param name="eventBus"></param>
        /// <param name="logger"></param>
        /// <returns></returns>
        public IGraphicsBackendResolver CreateResolver(
            IWindowContext windowContext,
            IEventBus      eventBus,
            ILogger        logger
            )
        {
            // ═══ Build renderer execution context
            var rendererContext =
                new GraphicsBackendContext(
                windowContext,
                eventBus
            );

            // ═══ Create backend resolver bound to the execution context
            IGraphicsBackendResolver resolver =
                new GraphicsBackendResolver(
                rendererContext,
                logger
            );

            return resolver;
        }
    }
}
