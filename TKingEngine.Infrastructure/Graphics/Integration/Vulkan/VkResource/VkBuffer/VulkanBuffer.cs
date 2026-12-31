using Silk.NET.Vulkan;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkMemory;

using TKingEngine.Neutral.Graphics.Buffer;

using Buffer         = Silk.NET.Vulkan.Buffer;
using VkDeviceHandle = Silk.NET.Vulkan.Device;

namespace TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkResource.VkBuffer
{
    /// <summary>
    ///     Concrete Vulkan implementation of the backend-neutral <see cref="GraphicsBuffer"/> contract.
    /// </summary>
    /// <remarks>
    ///     Memory is suballocated from <see cref="VulkanMemoryAllocator"/> rather than via
    ///     individual <c>vkAllocateMemory</c> calls. The backend selects host-visible memory
    ///     when CPU access or the descriptor preference requires it; otherwise device-local
    ///     memory is preferred.
    /// </remarks>
    internal sealed unsafe class VulkanBuffer : GraphicsBuffer
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly        ILogger     _logger;
        private static readonly LogCategory LogCategory = LogCategory.Vulkan;
        private static readonly string      LogContext  = nameof(VulkanBuffer);

        private readonly Vk                    _vkApi;
        private readonly VkDeviceHandle        _vkDevice;
        private readonly VulkanMemoryAllocator _allocator;
        private readonly ulong                 _sizeInBytes;
        private readonly bool                  _allowsCpuWrite;
        private          VulkanSuballocation   _suballocation;
        private          void*                 _mappedPointer;
        private          bool                  _isDisposed;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public override GraphicsBufferDescriptor Descriptor { get; }

        /// <summary>Native Vulkan buffer handle.</summary>
        public Buffer Handle { get; private set; }

        /// <summary>The backing device memory handle (provided by the suballocator).</summary>
        public DeviceMemory Memory => _suballocation.Memory;

        /// <summary>
        ///     CPU pointer into the persistently mapped host-visible range.
        ///     <see langword="null"/> for device-local buffers.
        /// </summary>
        public void* MappedPointer => _mappedPointer;

        /// <summary>Returns whether direct CPU writes were requested when the buffer was created.</summary>
        public bool AllowsCpuWrite => _allowsCpuWrite;

        /// <summary>Returns the immutable buffer capacity without re-reading the descriptor.</summary>
        public ulong SizeInBytes => _sizeInBytes;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTORS
        // ════════════════════════════════════════════════════════════════════════════════

        /// <summary>
        ///     Creates a GPU buffer without uploading any initial data.
        ///     For device-local buffers, supply data through a <see cref="Transfer.GraphicsTransferBatch"/>.
        ///     For host-visible buffers, write data via <see cref="MappedPointer"/>.
        /// </summary>
        public VulkanBuffer(
            Vk                       vkApi,
            VkDeviceHandle           vkDevice,
            VulkanMemoryAllocator    allocator,
            GraphicsBufferDescriptor descriptor,
            ILogger                  logger
            )
        {
            ArgumentNullException.ThrowIfNull(descriptor);
            ArgumentNullException.ThrowIfNull(logger);

            _vkApi          = vkApi;
            _vkDevice       = vkDevice;
            _allocator      = allocator;
            _logger         = logger;
            Descriptor      = descriptor;
            _sizeInBytes    = descriptor.SizeInBytes;
            _allowsCpuWrite = descriptor.AllowsCpuWrite;

            Allocate();
        }

        /// <summary>
        ///     Creates a GPU buffer and immediately uploads <paramref name="data"/> via a direct CPU
        ///     mapping when the selected allocation is host-visible. Device-local buffers must be
        ///     initialized via a <see cref="Transfer.GraphicsTransferBatch"/>.
        /// </summary>
        public VulkanBuffer(
            Vk                       vkApi,
            VkDeviceHandle           vkDevice,
            VulkanMemoryAllocator    allocator,
            GraphicsBufferDescriptor descriptor,
            ReadOnlySpan<byte>       data,
            ILogger                  logger
            )
            : this(vkApi, vkDevice, allocator, descriptor, logger)
        {
            if ((ulong)data.Length != descriptor.SizeInBytes)
                throw new ArgumentException(
                    "Data length must match the descriptor size.", nameof(data)
                    );

            if (!_suballocation.IsHostVisible)
                throw new InvalidOperationException(
                    $"VulkanBuffer: Cannot map-upload to device-local buffer (usage={descriptor.Usage}). " +
                    $"Use a GraphicsTransferBatch instead."
                    );

            fixed (byte* src = data)
                System.Buffer.MemoryCopy(
                    src,
                    _suballocation.MappedPointer,
                    (long)_suballocation.Size,
                    data.Length
                    );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // STATIC HELPERS
        // ════════════════════════════════════════════════════════════════════════════════

        /// <summary>Returns whether the descriptor requires or prefers host-visible memory.</summary>
        public static bool UsesHostVisibleMemory(GraphicsBufferDescriptor descriptor)
            => descriptor.CPUAccess != GraphicsBufferCpuAccess.None
               || descriptor.MemoryPreference == GraphicsBufferMemoryPreference.HostVisiblePreferred;

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════════════════
        public override void Dispose()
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

        // ════════════════════════════════════════════════════════════════════════════════
        // ALLOCATION
        // ════════════════════════════════════════════════════════════════════════════════
        private void Allocate()
        {
            BufferUsageFlags usage = GetBufferUsage(Descriptor.Usage);

            BufferCreateInfo createInfo = new()
            {
                SType       = StructureType.BufferCreateInfo,
                Size        = Descriptor.SizeInBytes,
                Usage       = usage,
                SharingMode = SharingMode.Exclusive
            };

            Result bufferResult = _vkApi.CreateBuffer(
                _vkDevice,
                ref createInfo,
                null,
                out Buffer buffer
                );
            if (bufferResult != Result.Success)
                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} Failed to create buffer: {bufferResult}"
                    );

            Handle = buffer;

            _vkApi.GetBufferMemoryRequirements(
                _vkDevice,
                Handle,
                out MemoryRequirements requirements
                );

            bool hostVisible = UsesHostVisibleMemory(Descriptor);
            MemoryPropertyFlags memFlags = hostVisible
                ? MemoryPropertyFlags.HostVisibleBit | MemoryPropertyFlags.HostCoherentBit
                : MemoryPropertyFlags.DeviceLocalBit;

            _suballocation = _allocator.Allocate(in requirements, memFlags);
            _mappedPointer = _suballocation.MappedPointer;

            Result bindResult = _vkApi.BindBufferMemory(
                _vkDevice, Handle, _suballocation.Memory, _suballocation.Offset
                );

            if (bindResult != Result.Success)
                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} Failed to bind buffer memory: {bindResult}"
                    );

            _logger.Debug(
                LogCategory, LogContext,
                $"Created VulkanBuffer | Usage={Descriptor.Usage} | Size={Descriptor.SizeInBytes} B " +
                $"| HostVisible={hostVisible}"
                );
        }

        private static BufferUsageFlags GetBufferUsage(GraphicsBufferUsage usage)
        {
            BufferUsageFlags result = 0;

            if ((usage & GraphicsBufferUsage.Vertex) != 0)
                result |= BufferUsageFlags.VertexBufferBit;
            if ((usage & GraphicsBufferUsage.Index) != 0)
                result |= BufferUsageFlags.IndexBufferBit;
            if ((usage & GraphicsBufferUsage.Uniform) != 0)
                result |= BufferUsageFlags.UniformBufferBit;
            if ((usage & GraphicsBufferUsage.Storage) != 0)
                result |= BufferUsageFlags.StorageBufferBit;
            if ((usage & GraphicsBufferUsage.Indirect) != 0)
                result |= BufferUsageFlags.IndirectBufferBit;
            if ((usage & GraphicsBufferUsage.TransferSource) != 0)
                result |= BufferUsageFlags.TransferSrcBit;
            if ((usage & GraphicsBufferUsage.TransferDestination) != 0)
                result |= BufferUsageFlags.TransferDstBit;

            return result;
        }
    }
}
