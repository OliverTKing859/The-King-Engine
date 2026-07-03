using Silk.NET.Vulkan;

using System;

using TKingEngine.Abstractions.Infrastructure.Logger;

using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkCore.VkInstance;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkDiagnostics.VkDebugMessenger;

namespace TKingEngine.Infrastructure.Graphics.API.Vulkan.VkDevice.VkDeviceContext
{
    /// <summary>
    ///     Represents the top-level Vulkan context.
    ///     Owns and initializes core Vulkan objects required for rendering,
    ///     including the API entry point, the Vulkan instance, and the debug messenger.
    /// </summary>
    internal sealed class VulkanDeviceContext : IDisposable
    {
        // ════════════════════════════════════════════════════════════
        // PUBLIC / PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Gets the Silk.NET Vulkan API entry point used to access all Vulkan commands.
        /// </summary>
        public Vk                   Api { get; }

        /// <summary>
        ///     Gets the initialized <see cref="VulkanInstance"/> wrapping the native <c>VkInstance</c>.
        /// </summary>
        public VulkanInstance       Instance { get; }

        /// <summary>
        ///     Gets the <see cref="VulkanDebugMessenger"/> that routes Vulkan validation layer
        ///     messages to the engine logger.
        /// </summary>
        public VulkanDebugMessenger DebugMessenger { get; }

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initializes a new instance of the <see cref="VulkanDeviceContext"/> class.
        ///     Acquires the Vulkan API, creates the instance, and attaches the debug messenger.
        /// </summary>
        /// <param name="logger">The engine logger used for diagnostics and validation output.</param>
        public VulkanDeviceContext(ILogger logger)
        {
            Api = Vk.GetApi();

            Instance = new VulkanInstance(Api, logger);

            DebugMessenger = new VulkanDebugMessenger(
                Api,
                Instance.Handle,
                logger
            );
        }


        // ════════════════════════════════════════════════════════════
        // IDisposable
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Dispose()
        {
            DebugMessenger?.Dispose();
            Instance?.Dispose();
            Api?.Dispose();
        }
    }
}
