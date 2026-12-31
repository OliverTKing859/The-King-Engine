using Silk.NET.Vulkan;

using TKingEngine.API.Infrastructure.Logger;

using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.Settings;
using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkCore.VkInstance;
using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkDiagnostics.VkDebugMessenger;

namespace TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkDevice.VkDeviceContext
{
    /// <summary>
    ///     🌋 Central Vulkan instance context managing the lifetime of the API entry point, Vulkan instance and validation messenger.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The <b>device context</b> acts as the primary bootstrap layer for the Vulkan backend,
    ///         encapsulating the native Silk.NET API bindings, global instance state, and validation diagnostic messaging.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="VulkanInstance"/>
    ///         <seealso cref="VulkanDebugMessenger"/>
    ///         <seealso cref="IDisposable"/>
    ///     </para>
    /// </remarks>
    internal sealed class VulkanDeviceContext : IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🛠️ Silk.NET Vulkan API entry point used to access low-level Vulkan commands.</summary>
        public Vk                   Api { get; }

        /// <summary>🪢 Active Vulkan instance managing global API context state.</summary>
        public VulkanInstance       Instance { get; }

        /// <summary>⚠️ Debug messenger capturing validation layer diagnostic messages.</summary>
        public VulkanDebugMessenger? DebugMessenger { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="VulkanDeviceContext"/> class.
        /// </summary>
        /// <remarks>
        ///     Acquires global Vulkan native commands via <see cref="Vk.GetApi"/>, instantiates
        ///     the core <see cref="VulkanInstance"/>, and binds the validation <see cref="VulkanDebugMessenger"/>.
        /// </remarks>
        /// <param name="settings">📦 <i>Vulkan API and validation settings.</i></param>
        /// <param name="logger">🖨️ <i>Engine logger instance used for rendering diagnostics.</i></param>
        public VulkanDeviceContext(VulkanSettings settings, ILogger logger)
        {
            ArgumentNullException.ThrowIfNull(settings);
            ArgumentNullException.ThrowIfNull(logger);

            Api = Vk.GetApi();

            Instance = new VulkanInstance(
                Api,
                settings,
                logger
                );

            if (settings.EnableValidateLayers)
            {
                DebugMessenger = new VulkanDebugMessenger(
                    Api,
                    Instance.Handle,
                    logger
                    );
            }
        }


        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧹 Releases all instance-level Vulkan objects in reverse ownership order.
        /// </summary>
        public void Dispose()
        {
            DebugMessenger?.Dispose();
            Instance?.Dispose();
            Api?.Dispose();
        }
    }
}
