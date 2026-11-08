using Silk.NET.Vulkan;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Graphics.Device;
using TKingEngine.Graphics.Resources;
using TKingEngine.Graphics.Integration.Vulkan.VkMemory;

using VkDeviceHandle = Silk.NET.Vulkan.Device;
using Buffer         = Silk.NET.Vulkan.Buffer;

namespace TKingEngine.Graphics.Integration.Vulkan.VkResource.VkBuffer
{
    /// <summary>
    ///     Concrete Vulkan implementation of the backend-neutral <see cref="GraphicsBuffer"/> contract.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Memory is suballocated from <see cref="VulkanMemoryAllocator"/> rather than via
    ///         individual <c>vkAllocateMemory</c> calls, reducing driver allocation pressure.
    ///     </para>
    ///     <para>
    ///         Memory tier is determined by <see cref="GraphicsBufferKind"/>:
    ///         <list type="bullet">
    ///             <item><see cref="GraphicsBufferKind.Vertex"/>, <see cref="GraphicsBufferKind.Index"/>,
    ///             <see cref="GraphicsBufferKind.Storage"/> → device-local. Requires a
    ///             <see cref="Transfer.GraphicsTransferBatch"/> to upload data.</item>
    ///             <item><see cref="GraphicsBufferKind.Staging"/>, <see cref="GraphicsBufferKind.Uniform"/> →
    ///             host-visible + coherent. Data may be written via the mapped pointer directly.</item>
    ///         </list>
    ///     </para>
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
        private          VulkanSuballocation   _suballocation;
        private bool _isDisposed;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTORS
        // ════════════════════════════════════════════════════════════════════════════════

        /// <summary>
        ///     Creates a GPU buffer without uploading any initial data.
        ///     For device-local buffers, supply data through a <see cref="Transfer.GraphicsTransferBatch"/>.
        ///     For host-visible buffers, write data via <see cref="MappedPointer"/>.
        /// </summary>
        public VulkanBuffer(
            GraphicsDevice           device,
            Vk                       vkApi,
            VkDeviceHandle           vkDevice,
            VulkanMemoryAllocator    allocator,
            GraphicsBufferDescriptor descriptor,
            ILogger                  logger)
        {
            Device = device ?? throw new ArgumentNullException(nameof(device));
            ArgumentNullException.ThrowIfNull(descriptor);
            ArgumentNullException.ThrowIfNull(logger);

            if (descriptor.IsEmpty)
                throw new ArgumentException("Graphics buffer descriptor cannot be empty.", nameof(descriptor));

            _vkApi     = vkApi;
            _vkDevice  = vkDevice;
            _allocator = allocator;
            _logger    = logger;
            Descriptor = descriptor;

            Allocate();
        }

        /// <summary>
        ///     Creates a GPU buffer and immediately uploads <paramref name="data"/> via a direct CPU
        ///     mapping.  Only valid for host-visible buffer kinds (<see cref="GraphicsBufferKind.Staging"/>,
        ///     <see cref="GraphicsBufferKind.Uniform"/>).
        ///     Device-local buffers must be initialized via a <see cref="Transfer.GraphicsTransferBatch"/>.
        /// </summary>
        public VulkanBuffer(
            GraphicsDevice           device,
            Vk                       vkApi,
            VkDeviceHandle           vkDevice,
            VulkanMemoryAllocator    allocator,
            GraphicsBufferDescriptor descriptor,
            ReadOnlySpan<byte>       data,
            ILogger                  logger)
            : this(device, vkApi, vkDevice, allocator, descriptor, logger)
        {
            if ((ulong)data.Length != descriptor.SizeInBytes)
                throw new ArgumentException(
                    "Data length must match the descriptor size.", nameof(data));

            if (!_suballocation.IsHostVisible)
                throw new InvalidOperationException(
                    $"VulkanBuffer: Cannot map-upload to device-local buffer (kind={descriptor.Kind}). " +
                    $"Use a GraphicsTransferBatch instead.");

            fixed (byte* src = data)
                System.Buffer.MemoryCopy(
                    src,
                    _suballocation.MappedPointer,
                    (long)_suballocation.Size,
                    data.Length);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public override GraphicsDevice           Device     { get; }
        public override GraphicsBufferDescriptor Descriptor { get; }

        /// <summary>Native Vulkan buffer handle.</summary>
        public Buffer Handle { get; private set; }

        /// <summary>The backing device memory handle (provided by the suballocator).</summary>
        public DeviceMemory Memory => _suballocation.Memory;

        /// <summary>
        ///     CPU pointer into the persistently mapped host-visible range.
        ///     <see langword="null"/> for device-local buffers.
        /// </summary>
        public void* MappedPointer => _suballocation.MappedPointer;

        // ════════════════════════════════════════════════════════════════════════════════
        // STATIC HELPERS
        // ════════════════════════════════════════════════════════════════════════════════

        /// <summary>Returns <see langword="true"/> for kinds allocated in device-local memory.</summary>
        public static bool IsDeviceLocalKind(GraphicsBufferKind kind)
            => kind is GraphicsBufferKind.Vertex
                    or GraphicsBufferKind.Index
                    or GraphicsBufferKind.Storage;

        /// <summary>Returns <see langword="true"/> for kinds that are host-visible and CPU-writable.</summary>
        public static bool IsHostWritableKind(GraphicsBufferKind kind)
            => kind is GraphicsBufferKind.DynamicVertex
                    or GraphicsBufferKind.DynamicIndex
                    or GraphicsBufferKind.Staging
                    or GraphicsBufferKind.Uniform;

        // ════════════════════════════════════════════════════════════════════════════════
        // ALLOCATION
        // ════════════════════════════════════════════════════════════════════════════════
        private void Allocate()
        {
            BufferUsageFlags usage = Descriptor.Kind switch
            {
                GraphicsBufferKind.Index        => BufferUsageFlags.IndexBufferBit
                                                 | BufferUsageFlags.TransferDstBit,
                GraphicsBufferKind.Staging      => BufferUsageFlags.TransferSrcBit,
                GraphicsBufferKind.Uniform      => BufferUsageFlags.UniformBufferBit,
                GraphicsBufferKind.Storage      => BufferUsageFlags.StorageBufferBit
                                                 | BufferUsageFlags.TransferDstBit,
                GraphicsBufferKind.DynamicVertex => BufferUsageFlags.VertexBufferBit,
                GraphicsBufferKind.DynamicIndex  => BufferUsageFlags.IndexBufferBit,
                _                               => BufferUsageFlags.VertexBufferBit
                                                 | BufferUsageFlags.TransferDstBit
            };

            BufferCreateInfo createInfo = new()
            {
                SType       = StructureType.BufferCreateInfo,
                Size        = Descriptor.SizeInBytes,
                Usage       = usage,
                SharingMode = SharingMode.Exclusive
            };

            Result bufferResult = _vkApi.CreateBuffer(_vkDevice, ref createInfo, null, out Buffer buffer);
            if (bufferResult != Result.Success)
                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} Failed to create buffer: {bufferResult}");

            Handle = buffer;

            _vkApi.GetBufferMemoryRequirements(_vkDevice, Handle, out MemoryRequirements requirements);

            MemoryPropertyFlags memFlags = IsDeviceLocalKind(Descriptor.Kind)
                ? MemoryPropertyFlags.DeviceLocalBit
                : MemoryPropertyFlags.HostVisibleBit | MemoryPropertyFlags.HostCoherentBit;

            _suballocation = _allocator.Allocate(in requirements, memFlags);

            Result bindResult = _vkApi.BindBufferMemory(
                _vkDevice, Handle, _suballocation.Memory, _suballocation.Offset);

            if (bindResult != Result.Success)
                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} Failed to bind buffer memory: {bindResult}");

            if (_logger.IsDebugEnabled(LogCategory))
                _logger.Debug(
                    LogCategory, LogContext,
                    $"Created VulkanBuffer | Kind={Descriptor.Kind} | Size={Descriptor.SizeInBytes} B " +
                    $"| DeviceLocal={IsDeviceLocalKind(Descriptor.Kind)}");
        }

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
                _vkApi.DestroyBuffer(_vkDevice, Handle, null);
                Handle = default;
            }

            _allocator.Free(in _suballocation);
        }
    }
}
