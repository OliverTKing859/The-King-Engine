using Silk.NET.Vulkan;

using System;

using TKingEngine.Abstractions.Engine.Infrastructure.Logger;

using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkCoreModule.VkDebugMessengerSubModule;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkCoreModule.VkInstanceSubModule;

namespace TKingEngine.Infrastructure.Graphics.API.Vulkan.VkDeviceModule.VkContextSubModule
{
    /// <summary>
    ///     Represents the top-level Vulkan context.
    ///     Owns and initializes core Vulkan objects required for rendering,
    ///     including the API entry point, the Vulkan instance, and the debug messenger.
    /// </summary>
    public sealed class VulkanContext : IDisposable
    {
        // ════════════════════════════════════════════════════════════
        // PUBLIC PROPERTIES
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
        ///     Initializes a new instance of the <see cref="VulkanContext"/> class.
        ///     Acquires the Vulkan API, creates the instance, and attaches the debug messenger.
        /// </summary>
        /// <param name="logger">The engine logger used for diagnostics and validation output.</param>
        public VulkanContext(ILogger logger)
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
