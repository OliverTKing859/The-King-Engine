using Silk.NET.Vulkan;

using System;

using TKingEngine.Abstractions.Engine.Infrastructure.Logger;

namespace TKingEngine.Infrastructure.Graphics.Vulkan.Command.CommandBuffer
{
    /// <summary>
    /// Allocates and manages a single primary <c>CommandBuffer</c> from a given
    /// <c>VkCommandPool</c>.
    ///
    /// Responsibilities:
    /// <list type="bullet">
    /// <item><description>Owns exactly one primary <c>CommandBuffer</c>.</description></item>
    /// <item><description>Tracks recording state internally.</description></item>
    /// <item><description>Exposes <see cref="Begin"/>, <see cref="End"/>, and <see cref="Reset"/> lifecycle methods.</description></item>
    /// </list>
    ///
    /// This class owns the <c>CommandBuffer</c> handle but NOT the pool.
    /// The pool is destroyed independently by <c>CommandPool</c>.
    /// </summary>
    public sealed unsafe class VulkanCommandBuffer : IDisposable
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Silk.NET Vulkan API reference
        private readonly Vk vkApi;
        // ═══ Logical device used for command buffer allocation and freeing
        private readonly Device vkDevice;
        // ═══ The pool this buffer was allocated from (not owned here)
        private readonly Silk.NET.Vulkan.CommandPool commandPool;

        // ═══ Tracks whether the command buffer is currently in the recording state
        private bool isRecording;


        // ═══ Engine logger
        private readonly ILogger logger;

        // ═══ Disposal guard — prevents double-free of the VkCommandBuffer handle
        private bool isDisposed;

        // ════════════════════════════════════════════════════════════
        // PUBLIC PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Gets the native <c>CommandBuffer</c> handle owned by this instance.
        /// Valid until <see cref="Dispose"/> is called.
        /// </summary>
        public Silk.NET.Vulkan.CommandBuffer Handle { get; private set; }

        /// <summary>
        /// Gets a value indicating whether this command buffer is currently
        /// in the recording state (between <see cref="Begin"/> and <see cref="End"/>).
        /// </summary>
        public bool IsRecording => isRecording;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Initializes a new instance of <see cref="VulkanCommandBuffer"/>
        /// and allocates the native primary <c>VkCommandBuffer</c> from the supplied pool.
        /// </summary>
        /// <param name="vkApi">
        /// The Silk.NET Vulkan API entry point.
        /// </param>
        /// <param name="vkDevice">
        /// The logical Vulkan device used for command buffer allocation.
        /// </param>
        /// <param name="commandPool">
        /// The command pool to allocate from. Not owned by this instance.
        /// </param>
        /// <param name="logger">
        /// The engine logger.
        /// </param>
        /// <exception cref="InvalidOperationException">
        /// Thrown when Vulkan command buffer allocation fails.
        /// </exception>
        public VulkanCommandBuffer(
            Vk          vkApi,
            Device      vkDevice,
            Silk.NET.Vulkan.CommandPool commandPool,
            ILogger     logger
            )
        {
            this.vkApi       = vkApi;
            this.vkDevice    = vkDevice;
            this.commandPool = commandPool;
            this.logger      = logger;

            AllocateCommandBuffer();

            logger.Info("VULKAN:CommandBuffer",
                "Vulkan command buffer allocated successfully."
            );
        }

        // ════════════════════════════════════════════════════════════
        // ALLOCATION
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Allocates one primary <c>VkCommandBuffer</c> from the supplied pool.
        /// </summary>
        private void AllocateCommandBuffer()
        {
            // ════════════════════════════════════════════════════════════
            // STEP 1 — COMMAND BUFFER ALLOCATE INFO
            // ════════════════════════════════════════════════════════════
            CommandBufferAllocateInfo commandBufferAllocateInfo = new()
            {
                SType = StructureType.CommandBufferAllocateInfo,

                // ═══ Source pool — not owned by this instance
                CommandPool = commandPool,

                // ═══ Primary buffers can be submitted directly to a queue
                Level = CommandBufferLevel.Primary,

                // ═══ Allocate exactly one buffer
                CommandBufferCount = 1
            };

            // ════════════════════════════════════════════════════════════
            // STEP 2 — ALLOCATE COMMAND BUFFER
            // ════════════════════════════════════════════════════════════
            Silk.NET.Vulkan.CommandBuffer commandBuffer;

            Result result = vkApi.AllocateCommandBuffers(
                vkDevice,
                &commandBufferAllocateInfo,
                &commandBuffer
                );

            if (result != Result.Success)
            {
                logger.Error("VULKAN:CommandBuffer",
                    $"Failed to allocate command buffer. Vulkan result: {result}"
                );

                throw new InvalidOperationException(
                    $"Failed to allocate Vulkan command buffer. Vulkan result: {result}"
                );
            }

            Handle = commandBuffer;

            logger.Debug("VULKAN:CommandBuffer",
                "VkCommandBuffer allocated | Level: Primary"
            );
        }

        // ════════════════════════════════════════════════════════════
        // RECORDING
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Begins recording commands into this command buffer.
        /// Sets usage to <see cref="CommandBufferUsageFlags.OneTimeSubmitBit"/> so
        /// the buffer is optimal for single-frame, single-submit workloads.
        /// </summary>
        /// <exception cref="InvalidOperationException">
        /// Thrown when the command buffer is already in the recording state,
        /// or when Vulkan reports a failure.
        /// </exception>
        public void Begin()
        {
            if (isRecording)
            {
                throw new InvalidOperationException(
                    "Cannot begin recording: command buffer is already in the recording state."
                );
            }

            // ════════════════════════════════════════════════════════════
            // COMMAND BUFFER BEGIN INFO
            // ════════════════════════════════════════════════════════════
            CommandBufferBeginInfo commandBufferBeginInfo = new()
            {
                SType = StructureType.CommandBufferBeginInfo,

                // ═══ Each recording is a one-time submission (optimal for per-frame use)
                // ═══ Future: use SimultaneousUseBit for Frames-In-Flight if needed
                Flags = CommandBufferUsageFlags.OneTimeSubmitBit
            };

            Result result = vkApi.BeginCommandBuffer(
                Handle,
                &commandBufferBeginInfo
            );

            if (result != Result.Success)
            {
                logger.Error("VULKAN:CommandBuffer",
                    $"Failed to begin command buffer recording. Vulkan result: {result}"
                );

                throw new InvalidOperationException(
                    $"Failed to begin Vulkan command buffer. Vulkan result: {result}"
                );
            }

            isRecording = true;

            logger.Debug("VULKAN:CommandBuffer",
                "Command buffer recording started."
            );
        }

        /// <summary>
        /// Ends recording of this command buffer.
        /// The buffer is ready for submission to a queue after this call.
        /// </summary>
        /// <exception cref="InvalidOperationException">
        /// Thrown when the command buffer is not currently in the recording state,
        /// or when Vulkan reports a failure.
        /// </exception>
        public void End()
        {
            if (!isRecording)
            {
                throw new InvalidOperationException(
                    "Cannot end recording: command buffer is not currently in the recording state."
                );
            }

            Result result = vkApi.EndCommandBuffer(Handle);

            if (result != Result.Success)
            {
                logger.Error("VULKAN:CommandBuffer",
                    $"Failed to end command buffer recording. Vulkan result: {result}"
                );

                throw new InvalidOperationException(
                    $"Failed to end Vulkan command buffer. Vulkan result: {result}"
                );
            }

            isRecording = false;

            logger.Debug("VULKAN:CommandBuffer",
                "Command buffer recording ended."
            );
        }

        /// <summary>
        /// Resets this command buffer to its initial state so it can be re-recorded.
        /// The pool must have been created with
        /// <see cref="CommandPoolCreateFlags.ResetCommandBufferBit"/> for this to be valid.
        /// </summary>
        /// <exception cref="InvalidOperationException">
        /// Thrown when the command buffer is currently in the recording state (call
        /// <see cref="End"/> first), or when Vulkan reports a failure.
        /// </exception>
        public void Reset()
        {
            if (isRecording)
            {
                throw new InvalidOperationException(
                    "Cannot reset command buffer while it is in the recording state. Call End() first."
                );
            }

            Result result = vkApi.ResetCommandBuffer(
                Handle,
                CommandBufferResetFlags.None
                );
            
            if (result != Result.Success)
            {
                logger.Error("VULKAN:CommandBuffer",
                    $"Failed to reset command buffer. Vulkan result: {result}"
                );

                throw new InvalidOperationException(
                    $"Failed to reset Vulkan command buffer. Vulkan result: {result}"
                );
            }

            logger.Debug("VULKAN:CommandBuffer",
                "Command buffer reset."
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
            if (Handle.Handle != 0)
            {
                Silk.NET.Vulkan.CommandBuffer handle = Handle;
                vkApi.FreeCommandBuffers(
                    vkDevice,
                    commandPool,
                    1,
                    &handle
                );

                // ═══ Reset handle to zero so callers can detect the invalid state
                Handle = default;
            }

            isDisposed = true;
            isRecording = false;

            logger.Debug("VULKAN:CommandBuffer",
                "Freed Vulkan command buffer."
            );
        }
    }
}
