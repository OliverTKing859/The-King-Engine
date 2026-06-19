using Silk.NET.Vulkan;

using System;

using TKingEngine.Abstractions.Engine.Infrastructure.Logger;

namespace TKingEngine.Infrastructure.Graphics.API.Vulkan.VkCommandModule.VkCommandPoolSubModule
{
    /// <summary>
    ///     Creates and manages the native Vulkan <c>CommandPool</c>.
    ///
    ///     The command pool is associated with a specific graphics queue family
    ///     and acts as the allocation source for Vulkan command buffers used
    ///     during rendering.
    ///
    ///     This class owns only the native command pool handle.
    ///     Command buffer allocation, recording, and overall lifecycle
    ///     orchestration are handled by higher-level rendering systems.
    /// </summary>
    public sealed unsafe class VulkanCommandPool : IDisposable
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Console Logger
        private readonly        ILogger     logger;
        // ═══ Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Vulkan;
        // ═══ Logging Context
        private static readonly string      LogContext  = "CommandPool";

        // ═══ Silk.NET Vulkan API reference
        private readonly Vk     vkApi;
        // ═══ Logical Vulkan device used for command pool operations
        private readonly Device vkDevice;

        // ═══ Disposal guard — prevents double-free of the VkCommandPool handle
        private bool isDisposed;

        // ════════════════════════════════════════════════════════════
        // PUBLIC / PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Gets the native <c>CommandPool</c> handle owned by this instance.
        ///     Valid until <see cref="Dispose"/> is called.
        /// </summary>
        public CommandPool Handle { get; private set; }

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initializes a new instance of <see cref="VulkanCommandPool"/>
        ///     and creates the native <c>CommandPool</c>.
        /// </summary>
        /// <param name="vkApi">
        ///     The Silk.NET Vulkan API entry point.
        /// </param>
        /// <param name="vkDevice">
        ///     The logical Vulkan device used for command pool creation.
        /// </param>
        /// <param name="graphicsFamilyIndex">
        ///     The queue family index of the graphics queue the pool will submit to.
        /// </param>
        /// <param name="logger">
        ///     The engine logger.
        /// </param>
        /// <exception cref="InvalidOperationException">
        ///     Thrown when Vulkan command pool creation fails.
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

            logger.Info(
                LogCategory,
                LogContext,
                "Vulkan command pool created successfully."
            );
        }

        // ════════════════════════════════════════════════════════════
        // ALLOCATION
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Creates the native Vulkan <c>CommandPool</c> for the specified
        ///     graphics queue family.
        ///
        ///     The pool is created with
        ///     <see cref="CommandPoolCreateFlags.ResetCommandBufferBit"/>
        ///     enabled so that individual command buffers can be reset
        ///     independently without resetting the entire pool.
        /// </summary>
        private void CreateCommandPool(uint graphicsFamilyIndex)
        {
            // ════════════════════════════════════════════════════════════
            // STEP 1 — COMMAND POOL CREATE INFO
            // ════════════════════════════════════════════════════════════
            CommandPoolCreateInfo commandPoolCreateInfo = new()
            {
                SType            = StructureType.CommandPoolCreateInfo,
                // ═══ Allow individual command buffers to be reset
                Flags            = CommandPoolCreateFlags.ResetCommandBufferBit,
                // ═══ Bind to the graphics queue family
                QueueFamilyIndex = graphicsFamilyIndex
            };

            // ════════════════════════════════════════════════════════════
            // STEP 2 — CREATE COMMAND POOL
            // ════════════════════════════════════════════════════════════
            CommandPool commandPool;

            Result result = vkApi.CreateCommandPool(
                vkDevice,
                &commandPoolCreateInfo,
                null,
                &commandPool
            );

            if (result != Result.Success)
            {
                logger.Error(
                    LogCategory,
                    LogContext,
                    $"Failed to create command pool. Vulkan result: {result}"
                );

                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} Failed to create Vulkan command pool. Vulkan result: {result}"
                );
            }

            // ═══ Store the successfully created native command pool handle
            Handle = commandPool;

            logger.Debug(
                LogCategory,
                LogContext,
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

            logger.Debug(
                LogCategory,
                LogContext,
                "Destroyed Vulkan command pool."
            );
        }
    }
}
