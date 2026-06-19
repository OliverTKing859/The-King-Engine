using Silk.NET.Vulkan;

using System;

using TKingEngine.Abstractions.Engine.Infrastructure.Logger;

using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkSynchronisationModule.VkSynchronizationSubModule;

namespace TKingEngine.Infrastructure.Graphics.API.Vulkan.VkCommandModule.VkCommandBufferSubModule
{
    /// <summary>
    ///     Allocates and manages a single primary Vulkan
    ///     <c>CommandBuffer</c>.
    ///
    ///     The command buffer is allocated from a supplied
    ///     <c>CommandPool</c> and provides a simplified API
    ///     for command recording and lifecycle management.
    ///
    ///     Responsibilities:
    ///     <list type="bullet">
    ///         <item><description>Owns exactly one primary command buffer.</description></item>
    ///         <item><description>Tracks command recording state.</description></item>
    ///         <item><description>Provides begin, end, and reset operations.</description></item>
    ///     </list>
    ///
    ///     This class owns the command buffer handle but does not own
    ///     the originating command pool.
    /// </summary>
    public sealed unsafe class VulkanCommandBuffer : IDisposable
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Console Logger
        private readonly        ILogger     logger;
        // ═══ Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Vulkan;
        // ═══ Logging Context
        private static readonly string      LogContext  = "CommandBuffer";

        // ═══ Silk.NET Vulkan API reference
        private readonly Vk          vkApi;
        // ═══ Logical device used for command buffer allocation and freeing
        private readonly Device      vkDevice;
        // ═══ The pool this buffer was allocated from (not owned here)
        private readonly CommandPool commandPool;

        // ═══ Tracks whether the command buffer is currently in the recording state
        private bool isRecording;

        // ═══ Disposal guard — prevents double-free of the VkCommandBuffer handle
        private bool isDisposed;

        // ════════════════════════════════════════════════════════════
        // PUBLIC / PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Gets the native <c>CommandBuffer</c> handle owned by this instance.
        ///     Valid until <see cref="Dispose"/> is called.
        /// </summary>
        public CommandBuffer[] Handles { get; private set; } = [];

        /// <summary>
        ///     Gets a value indicating whether this command buffer is currently
        ///     in the recording state (between <see cref="Begin"/> and <see cref="End"/>).
        /// </summary>
        public bool IsRecording => isRecording;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initializes a new instance of <see cref="VulkanCommandBuffer"/>
        ///     and allocates the native primary <c>VkCommandBuffer</c> from the supplied pool.
        /// </summary>
        /// <param name="vkApi">
        ///     The Silk.NET Vulkan API entry point.
        /// </param>
        /// <param name="vkDevice">
        ///     The logical Vulkan device used for command buffer allocation.
        /// </param>
        /// <param name="commandPool">
        ///     The command pool to allocate from. Not owned by this instance.
        /// </param>
        /// <param name="logger">
        ///     The engine logger.
        /// </param>
        /// <exception cref="InvalidOperationException">
        ///     Thrown when Vulkan command buffer allocation fails.
        /// </exception>
        public VulkanCommandBuffer(
            Vk          vkApi,
            Device      vkDevice,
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

        // ════════════════════════════════════════════════════════════
        // ALLOCATION
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Allocates a single primary Vulkan
        ///     <c>CommandBuffer</c> from the configured command pool.
        /// </summary>
        private void AllocateCommandBuffer()
        {
            // ════════════════════════════════════════════════════════════
            // STEP 1 — COMMAND BUFFER ALLOCATE INFO
            // ════════════════════════════════════════════════════════════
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

        // ════════════════════════════════════════════════════════════
        // RECORDING
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Begins recording commands into this command buffer.
        ///     Sets usage to <see cref="CommandBufferUsageFlags.OneTimeSubmitBit"/> so
        ///     the buffer is optimal for single-frame, single-submit workloads.
        /// </summary>
        /// <exception cref="InvalidOperationException">
        ///     Thrown when the command buffer is already in the recording state,
        ///     or when Vulkan reports a failure.
        /// </exception>
        public void Begin(int frameIndex)
        {
            if (isRecording)
            {
                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} Cannot begin recording: command buffer is already in the recording state."
                );
            }

            // ════════════════════════════════════════════════════════════
            // COMMAND BUFFER BEGIN INFO
            // ════════════════════════════════════════════════════════════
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

        /// <summary>
        ///     Ends recording of this command buffer.
        ///     The buffer is ready for submission to a queue after this call.
        /// </summary>
        /// <exception cref="InvalidOperationException">
        ///     Thrown when the command buffer is not currently in the recording state,
        ///     or when Vulkan reports a failure.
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

        /// <summary>
        ///     Resets this command buffer to its initial state so it can be re-recorded.
        ///     The pool must have been created with
        ///     <see cref="CommandPoolCreateFlags.ResetCommandBufferBit"/> for this to be valid.
        /// </summary>
        /// <exception cref="InvalidOperationException">
        ///     Thrown when the command buffer is currently in the recording state (call
        ///     <see cref="End"/> first), or when Vulkan reports a failure.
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

        // ════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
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
