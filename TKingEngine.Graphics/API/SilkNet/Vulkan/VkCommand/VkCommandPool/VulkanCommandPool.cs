using Silk.NET.Vulkan;
using VkDeviceHandle = global::Silk.NET.Vulkan.Device;

using System;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

namespace TKingEngine.Graphics.API.SilkNet.Vulkan.VkCommand.VkCommandPool
{
    /// <summary>
    ///     🌋 <b>Vulkan Command Pool</b> encapsulates a native Vulkan command pool used for command buffer allocation.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Encapsulates native <c>VkCommandPool</c> creation bound to a dedicated graphics queue family index.
    ///         Serves as the backing memory pool from which primary and secondary command buffers are allocated.
    ///     </para>
    ///     <para>
    ///         ⚙️ <i>Behavior:</i> Configures <see cref="CommandPoolCreateFlags.ResetCommandBufferBit"/> during creation to allow
    ///         individual command buffers to be reset independently without destroying or resetting the underlying pool.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="VkCommandBuffer.VulkanCommandBuffer"/>
    ///     </para>
    /// </remarks>
    internal sealed unsafe class VulkanCommandPool : IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console Logger.</i></summary>
        private readonly        ILogger     logger;
        /// <summary>📦 <i>Logging Category.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Vulkan;
        /// <summary>🧭 <i>Logging Context.</i></summary>
        private static readonly string      LogContext  = "CommandPool";

        /// <summary>🛠️ <i>Silk.NET Vulkan API reference.</i></summary>
        private readonly Vk     vkApi;
        /// <summary>🔌 <i>Logical Vulkan device context handle.</i></summary>
        private readonly VkDeviceHandle vkDevice;

        /// <summary>🔽 <i>Disposal status guard preventing redundant object teardown.</i></summary>
        private bool isDisposed;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 Native Vulkan command pool handle.</summary>
        public CommandPool Handle { get; private set; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="VulkanCommandPool"/> class and instantiates the native command pool.
        /// </summary>
        /// <param name="vkApi">🛠️ <i>The Silk.NET Vulkan API entry point used for native object creation.</i></param>
        /// <param name="vkDevice">🔌 <i>The logical Vulkan device context hosting the command pool.</i></param>
        /// <param name="graphicsFamilyIndex">🚦 <i>The queue family index of the targeted graphics submission queue.</i></param>
        /// <param name="logger">🖨️ <i>The engine logger instance used for diagnostics and status reporting.</i></param>
        /// <exception cref="InvalidOperationException">💥 Thrown when native Vulkan command pool creation fails.</exception>
        public VulkanCommandPool(
            Vk           vkApi,
            VkDeviceHandle vkDevice,
            uint         graphicsFamilyIndex,
            ILogger      logger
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

        // ════════════════════════════════════════════════════════════════════════════════
        // ALLOCATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🛠️ Creates the underlying native Vulkan command pool for the target queue family.
        /// </summary>
        /// <param name="graphicsFamilyIndex">🚦 <i>The queue family index bound to the new command pool.</i></param>
        /// <exception cref="InvalidOperationException">💥 Thrown when native command pool creation fails.</exception>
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

            // ════════════════════════════════════════════════════════════════════════════════
            // STEP 2 — CREATE COMMAND POOL
            // ════════════════════════════════════════════════════════════════════════════════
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

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧹 Releases native <see cref="CommandPool"/> handles allocated by this instance.
        /// </summary>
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
