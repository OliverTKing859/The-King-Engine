using Silk.NET.Vulkan;
using VkDeviceHandle = global::Silk.NET.Vulkan.Device;

using System;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.Graphics.API.SilkNet.Vulkan.VkSynchronization;

namespace TKingEngine.Graphics.API.SilkNet.Vulkan.VkCommand.VkCommandBuffer
{
    /// <summary>
    ///     🌋 <b>Vulkan Command Buffer</b> handles allocation, recording lifecycle, recording state tracking and reset operations for per-frame Vulkan command buffers.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Allocates primary native <c>VkCommandBuffer</c> handles per flight frame from an external <see cref="VulkanCommandPool.VulkanCommandPool"/>.
    ///         Provides explicit lifecycle control for single-frame recording operations.
    ///     </para>
    ///     <para>
    ///         The primary lifecycle states managed by this class include:
    ///         <list type="bullet">
    ///             <item>
    ///                 <term><see cref="Begin"/></term>
    ///                 <description>🚀 <i>Opens command recording state with single-submit flag settings.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="End"/></term>
    ///                 <description>🧹 <i>Finalizes recording state, preparing buffers for queue submission.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Reset"/></term>
    ///                 <description>📦 <i>Resets command buffer state back to unrecorded initial status.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="VulkanCommandPool.VulkanCommandPool"/>
    ///         <seealso cref="VkCommandRecorder.VulkanCommandRecorder"/>
    ///         <seealso cref="VulkanSynchronization"/>
    ///     </para>
    /// </remarks>
    internal sealed unsafe class VulkanCommandBuffer : IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console Logger.</i></summary>
        private readonly        ILogger     logger;
        /// <summary>📦 <i>Logging Category.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Vulkan;
        /// <summary>🧭 <i>Logging Context.</i></summary>
        private static readonly string      LogContext  = "CommandBuffer";

        /// <summary>🛠️ <i>Silk.NET Vulkan API reference.</i></summary>
        private readonly Vk          vkApi;
        /// <summary>🔌 <i>Logical Vulkan device context handle.</i></summary>
        private readonly VkDeviceHandle vkDevice;
        /// <summary>💾 <i>Parent command pool hosting buffer memory.</i></summary>
        private readonly CommandPool commandPool;

        /// <summary>🚩 <i>Recording state indicator flag.</i></summary>
        private bool isRecording;

        /// <summary>🔽 <i>Disposal status guard preventing redundant object teardown.</i></summary>
        private bool isDisposed;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 Array of native Vulkan command buffer handles mapped per frame in flight.</summary>
        public CommandBuffer[] Handles { get; private set; } = [];

        /// <summary>🚩 Gets a value indicating whether the command buffer is currently in the recording state.</summary>
        public bool IsRecording => isRecording;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="VulkanCommandBuffer"/> class and allocates primary command buffers.
        /// </summary>
        /// <param name="vkApi">🛠️ <i>The Silk.NET Vulkan API entry point used for buffer allocation.</i></param>
        /// <param name="vkDevice">🔌 <i>The logical Vulkan device context managing the native objects.</i></param>
        /// <param name="commandPool">💾 <i>The parent native command pool allocation source.</i></param>
        /// <param name="logger">🖨️ <i>The engine logger instance used for recording allocation diagnostics.</i></param>
        /// <exception cref="InvalidOperationException">💥 Thrown when native command buffer allocation fails.</exception>
        public VulkanCommandBuffer(
            Vk           vkApi,
            VkDeviceHandle vkDevice,
            CommandPool commandPool,
            ILogger     logger
            )
        {
            this.vkApi       = vkApi;
            this.vkDevice    = vkDevice;
            this.commandPool = commandPool;
            this.logger      = logger;

            AllocateCommandBuffer();

            logger.Info(
                LogCategory,
                LogContext,
                "Vulkan command buffer allocated successfully."
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // ALLOCATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🛠️ Allocates primary command buffers from the parent pool for all frames in flight.
        /// </summary>
        /// <exception cref="InvalidOperationException">💥 Thrown when native buffer allocation fails.</exception>
        private void AllocateCommandBuffer()
        {
            // ════════════════════════════════════════════════════════════════════════════════
            // COMMAND BUFFER ALLOCATE INFO
            // ════════════════════════════════════════════════════════════════════════════════
            CommandBufferAllocateInfo commandBufferAllocateInfo = new()
            {
                SType              = StructureType.CommandBufferAllocateInfo,
                // ═══ Source pool — not owned by this instance
                CommandPool        = commandPool,
                // ═══ Primary buffers can be submitted directly to a queue
                Level              = CommandBufferLevel.Primary,
                // ═══ Allocate exactly one buffer
                CommandBufferCount = (uint)VulkanSynchronization.MaxFramesInFlight
            };

            Handles = new CommandBuffer[VulkanSynchronization.MaxFramesInFlight];

            fixed (CommandBuffer* pBuffers = Handles)
            {
                Result result = vkApi.AllocateCommandBuffers(
                vkDevice,
                &commandBufferAllocateInfo,
                pBuffers
                );

                if (result != Result.Success)
                {
                    logger.Error(
                        LogCategory,
                        LogContext,
                        $"Failed to allocate command buffer. Vulkan result: {result}"
                    );

                    throw new InvalidOperationException(
                        $"{LogCategory}:{LogContext} Failed to allocate Vulkan command buffer. Vulkan result: {result}"
                    );
                }
            }

            logger.Debug(
                LogCategory,
                LogContext,
                "VkCommandBuffer allocated | Count: {VulkanSynchronization.MaxFramesInFlight} | Level: Primary"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RECORDING
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚀 Begins recording using the engine's current one-time submission strategy.
        /// </summary>
        /// <param name="frameIndex">🔢 <i>The active frame in flight index corresponding to the targeted command buffer handle.</i></param>
        /// <exception cref="InvalidOperationException">
        ///     💥 Thrown when the buffer is already in the recording state or native begin operations fail.
        /// </exception>
        public void Begin(int frameIndex)
        {
            if (isRecording)
            {
                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} Cannot begin recording: command buffer is already in the recording state."
                );
            }

            // ════════════════════════════════════════════════════════════════════════════════
            // COMMAND BUFFER BEGIN INFO
            // ════════════════════════════════════════════════════════════════════════════════
            CommandBufferBeginInfo commandBufferBeginInfo = new()
            {
                SType = StructureType.CommandBufferBeginInfo,
                // ═══ Each recording is a one-time submission (optimal for per-frame use)
                // ═══ One-time submission is optimal for per-frame command buffer recording
                Flags = CommandBufferUsageFlags.OneTimeSubmitBit
            };

            Result result = vkApi.BeginCommandBuffer(
                Handles[frameIndex],
                &commandBufferBeginInfo
            );

            if (result != Result.Success)
            {
                logger.Error(
                    LogCategory,
                    LogContext,
                    $"Failed to begin command buffer [{frameIndex}]. Vulkan result: {result}"
                );

                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} Failed to begin command buffer [{frameIndex}]. Vulkan result: {result}"
                );
            }

            isRecording = true;

            logger.Trace(
                LogCategory,
                LogContext,
                $"Command buffer [{frameIndex}] recording started."
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // END RECORDING
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧹 Finalizes command recording for the specified frame index, enabling queue submission.
        /// </summary>
        /// <param name="frameIndex">🔢 <i>The active frame in flight index corresponding to the targeted command buffer handle.</i></param>
        /// <exception cref="InvalidOperationException">
        ///     💥 Thrown when the buffer is not in the recording state or native end operations fail.
        /// </exception>
        public void End(int frameIndex)
        {
            if (!isRecording)
            {
                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} Cannot end recording: command buffer is not currently in the recording state."
                );
            }

            Result result = vkApi.EndCommandBuffer(
                Handles[frameIndex]
            );

            if (result != Result.Success)
            {
                logger.Error(
                    LogCategory,
                    LogContext,
                    $"Failed to end command buffer [{frameIndex}]. Vulkan result: {result}"
                );

                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} Failed to end command buffer [{frameIndex}]. Vulkan result: {result}"
                );
            }

            isRecording = false;

            logger.Trace(
                LogCategory,
                LogContext,
                $"Command buffer [{frameIndex}] recording ended."
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RESET
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     📦 Resets the specified command buffer to its initial unrecorded state.
        /// </summary>
        /// <param name="frameIndex">🔢 <i>The active frame in flight index corresponding to the targeted command buffer handle.</i></param>
        /// <exception cref="InvalidOperationException">
        ///     💥 Thrown when attempting to reset while actively recording or when native reset calls fail.
        /// </exception>
        public void Reset(int frameIndex)
        {
            if (isRecording)
            {
                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} Cannot reset command buffer while it is in the recording state. Call End() first."
                );
            }

            Result result = vkApi.ResetCommandBuffer(
                Handles[frameIndex],
                CommandBufferResetFlags.None
            );
            
            if (result != Result.Success)
            {
                logger.Error(
                    LogCategory,
                    LogContext,
                    $"Failed to reset command buffer [{frameIndex}]. Vulkan result: {result}"
                );

                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} Failed to reset command buffer [{frameIndex}]. Vulkan result: {result}"
                );
            }

            logger.Trace(
                LogCategory,
                LogContext,
                $"Command buffer [{frameIndex}] reset."
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧹 Frees all allocated primary command buffers back to their originating command pool.
        /// </summary>
        public void Dispose()
        {
            if (isDisposed)
                return;

            // ═══ Free the command buffer back to its parent pool
            if (Handles.Length > 0)
            {
                fixed (CommandBuffer* pBuffers = Handles)
                {
                    vkApi.FreeCommandBuffers(
                        vkDevice,
                        commandPool,
                        (uint)Handles.Length,
                        pBuffers
                    );
                }

                // ═══ Reset handle to zero so callers can detect the invalid state
                Handles = [];
            }

            isDisposed  = true;
            isRecording = false;

            logger.Debug(
                LogCategory,
                LogContext,
                "Freed Vulkan command buffer."
            );
        }
    }
}
