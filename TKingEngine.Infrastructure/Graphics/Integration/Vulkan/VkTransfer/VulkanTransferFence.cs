using Silk.NET.Vulkan;

using TKingEngine.Neutral.Graphics.Transfer;

using VkDeviceHandle = Silk.NET.Vulkan.Device;

namespace TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkTransfer
{
    /// <summary>
    ///     Vulkan implementation of <see cref="GraphicsTransferFence"/>.
    /// </summary>
    /// <remarks>
    ///     Owns the <c>VkFence</c>, the one-time transfer <c>VkCommandBuffer</c>,
    ///     and all <see cref="VulkanStagingBuffer"/> instances whose memory must remain alive
    ///     until the GPU has consumed the transfer commands.
    ///     Resources are released when <see cref="Dispose"/> is called after the fence signals.
    /// </remarks>
    internal sealed unsafe class VulkanTransferFence : GraphicsTransferFence
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // SHARED EMPTY COLLECTION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>Shared empty list used by no-op queue fences to avoid per-fence allocation.</summary>
        internal static readonly List<VulkanStagingBuffer> EmptyStagingBuffers = new(0);

        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly Vk                        _vkApi;
        private readonly VkDeviceHandle            _vkDevice;
        private readonly Fence                     _fence;
        private readonly CommandBuffer             _commandBuffer; // default = no-op fence (no cmd buf to free)
        private readonly CommandPool               _commandPool;   // pool to free _commandBuffer back to
        private readonly List<VulkanStagingBuffer> _stagingBuffers;
        private          bool                      _waited;
        private          bool                      _isDisposed;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public override bool IsComplete
        {
            get
            {
                if (_waited || _fence.Handle == 0)
                    return true;

                Result status = _vkApi.GetFenceStatus(_vkDevice, _fence);

                return status == Result.Success;
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public VulkanTransferFence(
            Vk                        vkApi,
            VkDeviceHandle            vkDevice,
            Fence                     fence,
            CommandBuffer             commandBuffer,
            CommandPool               commandPool,
            List<VulkanStagingBuffer> stagingBuffers
            )
        {
            _vkApi          = vkApi;
            _vkDevice       = vkDevice;
            _fence          = fence;
            _commandBuffer  = commandBuffer;
            _commandPool    = commandPool;
            _stagingBuffers = stagingBuffers;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // WAIT
        // ════════════════════════════════════════════════════════════════════════════════
        public override void Wait()
        {
            if (_waited || _fence.Handle == 0)
                return;

            Fence fence = _fence;
            Result result = _vkApi.WaitForFences(
                _vkDevice,
                fenceCount: 1,
                &fence,
                waitAll: true,
                timeout: ulong.MaxValue
                );

            if (result != Result.Success)
                throw new InvalidOperationException(
                    $"VulkanTransferFence: vkWaitForFences failed: {result}"
                    );

            _waited = true;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════════════════
        public override void Dispose()
        {
            if (_isDisposed)
                return;

            _isDisposed = true;

            // Ensure GPU work is complete before releasing resources.
            Wait();

            // Free the one-time command buffer back to its pool.
            if (_commandBuffer.Handle != 0 && _commandPool.Handle != 0)
            {
                CommandBuffer cb = _commandBuffer;
                _vkApi.FreeCommandBuffers(
                    _vkDevice,
                    _commandPool,
                    1,
                    &cb
                    );
            }

            // Release all staging buffers; their suballocations return to the allocator.
            if (!ReferenceEquals(_stagingBuffers, EmptyStagingBuffers))
            {
                foreach (VulkanStagingBuffer staging in _stagingBuffers)
                    staging.Dispose();
                _stagingBuffers.Clear();
            }

            // Destroy the fence.
            if (_fence.Handle != 0)
                _vkApi.DestroyFence(
                    _vkDevice,
                    _fence,
                    null
                    );
        }
    }
}
