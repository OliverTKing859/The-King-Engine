using Silk.NET.Vulkan;

using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkMemory;

using VkBuffer       = Silk.NET.Vulkan.Buffer;
using VkDeviceHandle = Silk.NET.Vulkan.Device;

namespace TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkTransfer
{
    /// <summary>
    ///     A transient host-visible buffer used internally by <see cref="VulkanTransferBatch"/>
    ///     as a CPU-to-GPU staging region.
    /// </summary>
    /// <remarks>
    ///     Owned exclusively by the transfer system.  Not exposed as a
    ///     <see cref="Resources.GraphicsBuffer"/>.
    ///     Allocates from <see cref="VulkanMemoryAllocator"/> and returns the suballocation on
    ///     <see cref="Dispose"/>.
    /// </remarks>
    internal sealed unsafe class VulkanStagingBuffer : IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly Vk                    _vkApi;
        private readonly VkDeviceHandle        _vkDevice;
        private readonly VulkanMemoryAllocator _allocator;
        private          VulkanSuballocation   _suballocation;
        private          bool                  _isDisposed;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public VkBuffer Handle { get; private set; }
        public ulong  Size   { get; }

        /// <summary>CPU-accessible pointer into the mapped staging region.</summary>
        public void* MappedPointer => _suballocation.MappedPointer;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public VulkanStagingBuffer(
            Vk                    vkApi,
            VkDeviceHandle        vkDevice,
            VulkanMemoryAllocator allocator,
            ulong                 size
            )
        {
            _vkApi     = vkApi;
            _vkDevice  = vkDevice;
            _allocator = allocator;
            Size       = size;

            BufferCreateInfo createInfo = new()
            {
                SType       = StructureType.BufferCreateInfo,
                Size        = size,
                Usage       = BufferUsageFlags.TransferSrcBit,
                SharingMode = SharingMode.Exclusive
            };

            if (vkApi.CreateBuffer(
                vkDevice,
                ref createInfo,
                null,
                out VkBuffer buffer
                ) != Result.Success)
                throw new InvalidOperationException(
                    "VulkanStagingBuffer: Failed to create buffer."
                    );

            Handle = buffer;

            vkApi.GetBufferMemoryRequirements(
                vkDevice,
                Handle,
                out MemoryRequirements requirements
                );

            _suballocation = allocator.Allocate(
                in requirements,
                MemoryPropertyFlags.HostVisibleBit | MemoryPropertyFlags.HostCoherentBit
                );

            if (vkApi.BindBufferMemory(
                vkDevice,
                Handle,
                _suballocation.Memory,
                _suballocation.Offset
                ) != Result.Success)
                throw new InvalidOperationException(
                    "VulkanStagingBuffer: Failed to bind buffer memory."
                    );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════════════════
        public void Dispose()
        {
            if (_isDisposed)
                return;

            _isDisposed = true;

            if (Handle.Handle != 0)
            {
                _vkApi.DestroyBuffer(
                    _vkDevice,
                    Handle,
                    null
                    );
                Handle = default;
            }

            _allocator.Free(in _suballocation);
        }
    }
}
