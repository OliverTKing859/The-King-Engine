using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Graphics.API.SilkNet.Vulkan;
using TKingEngine.Graphics.API.SilkNet.Vulkan.Settings;
using TKingEngine.Graphics.Data;

using TKingEngine.Internal.Graphics.Config;
using TKingEngine.Internal.Graphics.Settings;

namespace TKingEngine.Graphics.Backend
{
    /// <summary>
    ///     Selects the concrete backend associated with the configured settings type.
    /// </summary>
    internal sealed class GraphicsBackendFactory : IGraphicsBackendFactory
    {
        public IGraphicsBackend Create(
            GraphicsSettings settings,
            GraphicsConfig config,
            GraphicsSurfaceInfo surface,
            ILogger logger
        )
        {
            ArgumentNullException.ThrowIfNull(settings);
            ArgumentNullException.ThrowIfNull(config);
            ArgumentNullException.ThrowIfNull(logger);

            IGraphicsBackend backend = settings switch
            {
                VulkanSettings vulkan => new VulkanBackend(surface, config, vulkan, logger),
                _ => throw new NotSupportedException(
                    $"No graphics backend is registered for settings type '{settings.GetType().Name}'."
                )
            };

            logger.Info(
                LogCategory.Backend,
                nameof(GraphicsBackendFactory),
                $"Graphics backend resolved: '{backend.Name}'"
            );

            return backend;
        }
    }
}
