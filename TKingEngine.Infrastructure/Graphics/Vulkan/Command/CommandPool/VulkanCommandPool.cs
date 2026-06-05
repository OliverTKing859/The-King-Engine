using Silk.NET.Vulkan;

using System;

using TKingEngine.Abstractions.Engine.Infrastructure.Logger;

namespace TKingEngine.Infrastructure.Graphics.Vulkan.Command.CommandPool
{
    /// <summary>
    /// Creates and manages the native Vulkan command pool (<c>CommandPool</c>).
    /// The pool is bound to a specific graphics queue family and serves as the
    /// allocator for all <c>CommandBuffer</c> objects used in rendering.
    ///
    /// This class owns ONLY the Vulkan command pool handle.
    /// Lifecycle orchestration is handled externally by the render system.
    /// </summary>
    public sealed unsafe class VulkanCommandPool : IDisposable
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Silk.NET Vulkan API reference
        private readonly Vk vkApi;
        // ═══ Logical device for swapchain creation/destruction
        private readonly Device vkDevice;

        // ═══ Engine logger
        private readonly ILogger logger;

        // ═══ Disposal guard — prevents double-free of the VkCommandPool handle
        private bool isDisposed;

        // ════════════════════════════════════════════════════════════
        // PUBLIC PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Gets the native <c>CommandPool</c> handle owned by this instance.
        /// Valid until <see cref="Dispose"/> is called.
        /// </summary>
        public Silk.NET.Vulkan.CommandPool Handle { get; private set; }

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Initializes a new instance of <see cref="VulkanCommandPool"/>
        /// and creates the native <c>CommandPool</c>.
        /// </summary>
        /// <param name="vkApi">
        /// The Silk.NET Vulkan API entry point.
        /// </param>
        /// <param name="vkDevice">
        /// The logical Vulkan device used for command pool creation.
        /// </param>
        /// <param name="graphicsFamilyIndex">
        /// The queue family index of the graphics queue the pool will submit to.
        /// </param>
        /// <param name="logger">
        /// The engine logger.
        /// </param>
        /// <exception cref="InvalidOperationException">
        /// Thrown when Vulkan command pool creation fails.
        /// </exception>
        public VulkanCommandPool(
            Vk      vkApi,
            Device  vkDevice,
            uint    graphicsFamilyIndex,
            ILogger logger
            )
        {
            this.vkApi    = vkApi;
            this.vkDevice = vkDevice;
            this.logger   = logger;

            CreateCommandPool(graphicsFamilyIndex);

            logger.Info("VULKAN:CommandPool",
                "Vulkan command pool created successfully."
            );
        }

        // ════════════════════════════════════════════════════════════
        // ALLOCATION
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Creates the native <c>CommandPool</c> for the given graphics queue family.
        /// <list type="bullet">
        /// <item>
        /// <description>
        /// <see cref="CommandPoolCreateFlags.ResetCommandBufferBit"/> is set so that
        /// individual command buffers can be reset independently without resetting
        /// the entire pool.
        /// </description>
        /// </item>
        /// </list>
        /// </summary>
        /// <param name="graphicsFamilyIndex">
        /// The queue family index the pool is bound to.
        /// </param>
        private void CreateCommandPool(uint graphicsFamilyIndex)
        {
            // ════════════════════════════════════════════════════════════
            // STEP 1 — COMMAND POOL CREATE INFO
            // ════════════════════════════════════════════════════════════
            CommandPoolCreateInfo commandPoolCreateInfo = new()
            {
                SType = StructureType.CommandPoolCreateInfo,

                // ═══ Allow individual command buffers to be reset
                Flags = CommandPoolCreateFlags.ResetCommandBufferBit,

                // ═══ Bind to the graphics queue family
                QueueFamilyIndex = graphicsFamilyIndex
            };

            // ════════════════════════════════════════════════════════════
            // STEP 2 — CREATE COMMAND POOL
            // ════════════════════════════════════════════════════════════
            Silk.NET.Vulkan.CommandPool commandPool;

            Result result = vkApi.CreateCommandPool(
                vkDevice,
                &commandPoolCreateInfo,
                null,
                &commandPool
            );

            if (result != Result.Success)
            {
                logger.Error("VULKAN:CommandPool",
                    $"Failed to create command pool. Vulkan result: {result}"
                );

                throw new InvalidOperationException(
                    $"Failed to create Vulkan command pool. Vulkan result: {result}"
                );
            }

            Handle = commandPool;

            logger.Debug("VULKAN:CommandPool",
                $"VkCommandPool created | QueueFamilyIndex: {graphicsFamilyIndex}"
            );
        }

        // ════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Dispose()
        {
            if (isDisposed)
                return;

            // ═══ Destroy the command pool only when the handle is valid
            if (Handle.Handle != 0)
            {
                vkApi.DestroyCommandPool(
                    vkDevice,
                    Handle,
                    null
                    );

                // ═══ Reset handle to zero so callers can detect the invalid state
                Handle = default;
            }

            isDisposed = true;

            logger.Debug("VULKAN:CommandPool",
                "Destroyed Vulkan command pool."
            );
        }
    }
}
