using TKingEngine.Abstractions.Core.Event;
using TKingEngine.Abstractions.Infrastructure.Graphics.Backend;
using TKingEngine.Abstractions.Infrastructure.Graphics.Backend.Settings;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Infrastructure.Window.Handle;

namespace TKingEngine.Infrastructure.Graphics.API.Vulkan
{
    /// <summary>
    ///     Creates a <see cref="VulkanBackend"/> pre-loaded with all
    ///     construction-time context (window handle, event bus, logger).
    /// </summary>
    /// <remarks>
    ///     Module-level context (moduleContext, moduleRegistry, runtimeRegistry)
    ///     is retained for future extensibility (e.g. runtime service look-ups
    ///     from within the Vulkan backend).
    ///
    ///     Layer: TKingEngine.Infrastructure
    /// </remarks>
    public sealed class VulkanBackendFactory : IRendererBackendFactory
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        private readonly IEventBus eventBus;
        private readonly ILogger   logger;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        public VulkanBackendFactory(
            IEventBus eventBus,
            ILogger   logger
            )
        {
            this.eventBus = eventBus;
            this.logger   = logger;
        }

        // ════════════════════════════════════════════════════════════
        // RENDERER BACKEND FACTORY
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public IRendererBackend Create(
            GraphicsBackendSettings settings,
            INativeWindowHandle windowHandle
            )
        {
            return new VulkanBackend(
                windowHandle,
                eventBus,
                logger
            );
        }
    }
}
 