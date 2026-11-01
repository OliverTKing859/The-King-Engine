using Silk.NET.Vulkan;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Graphics.Device;
using TKingEngine.Graphics.Resources;

using VkDeviceHandle = Silk.NET.Vulkan.Device;
using Buffer         = Silk.NET.Vulkan.Buffer;

namespace TKingEngine.Graphics.Integration.Vulkan.VkResource.VkBuffer
{
    /// <summary>
    ///     Concrete Vulkan implementation of the backend-neutral GraphicsBuffer contract.
    /// </summary>
    internal sealed unsafe class VulkanBuffer : GraphicsBuffer
    {
        private readonly        ILogger     _logger;
        private static readonly LogCategory LogCategory = LogCategory.Vulkan;
        private static readonly string      LogContext  = nameof(VulkanBuffer);

        private readonly Vk             _vkApi;
        private readonly VkDeviceHandle _vkDevice;
        private readonly PhysicalDevice _vkPhysicalDevice;

        private bool _isDisposed;

        public VulkanBuffer(
            GraphicsDevice           device,
            Vk                       vkApi,
            VkDeviceHandle           vkDevice,
            PhysicalDevice           vkPhysicalDevice,
            GraphicsBufferDescriptor descriptor,
            ReadOnlySpan<byte>       data,
            ILogger                  logger
            )
        {
            Device = device ?? throw new ArgumentNullException(nameof(device));

            ArgumentNullException.ThrowIfNull(descriptor);
            ArgumentNullException.ThrowIfNull(logger);

            if (descriptor.IsEmpty)
                throw new ArgumentException("Graphics buffer descriptor cannot be empty.", nameof(descriptor));

            if ((ulong)data.Length != descriptor.SizeInBytes)
                throw new ArgumentException("Graphics buffer data length must match the descriptor size.", nameof(data));

            this._vkApi            = vkApi;
            this._vkDevice         = vkDevice;
            this._vkPhysicalDevice = vkPhysicalDevice;
            this._logger           = logger;
            Descriptor            = descriptor;

            CreateBuffer(data);
        }

        public override GraphicsDevice           Device     { get; }

        public override GraphicsBufferDescriptor Descriptor { get; }

        public Buffer       Handle { get; private set; }

        public DeviceMemory Memory { get; private set; }

        private void CreateBuffer(ReadOnlySpan<byte> data)
        {
            BufferUsageFlags usage = Descriptor.Kind switch
            {
                GraphicsBufferKind.Index   => BufferUsageFlags.IndexBufferBit,
                GraphicsBufferKind.Staging => BufferUsageFlags.TransferSrcBit,
                _ => BufferUsageFlags.VertexBufferBit
            };

            BufferCreateInfo bufferCreateInfo = new()
            {
                SType       = StructureType.BufferCreateInfo,
                Size        = Descriptor.SizeInBytes,
                Usage       = usage,
                SharingMode = SharingMode.Exclusive
            };

            Result bufferResult = _vkApi.CreateBuffer(_vkDevice, ref bufferCreateInfo, null, out Buffer buffer);
            if (bufferResult != Result.Success)
                throw new InvalidOperationException($"{LogCategory}:{LogContext} Failed to create buffer: {bufferResult}");

            Handle = buffer;

            _vkApi.GetBufferMemoryRequirements(
                _vkDevice,
                Handle,
                out MemoryRequirements requirements
            );

            MemoryAllocateInfo allocationInfo = new()
            {
                SType = StructureType.MemoryAllocateInfo,
                AllocationSize = requirements.Size,
                MemoryTypeIndex = FindMemoryType(
                    requirements.MemoryTypeBits,
                    MemoryPropertyFlags.HostVisibleBit | MemoryPropertyFlags.HostCoherentBit
                )
            };

            Result allocationResult = _vkApi.AllocateMemory(
                _vkDevice,
                ref allocationInfo,
                null,
                out DeviceMemory memory
            );

            if (allocationResult != Result.Success)
                throw new InvalidOperationException($"{LogCategory}:{LogContext} Failed to allocate buffer memory: {allocationResult}");

            Memory = memory;

            Result bindResult = _vkApi.BindBufferMemory(
                _vkDevice,
                Handle,
                Memory,
                0
            );

            if (bindResult != Result.Success)
                throw new InvalidOperationException($"{LogCategory}:{LogContext} Failed to bind buffer memory: {bindResult}");

            void* destination;

            Result mapResult = _vkApi.MapMemory(
                _vkDevice,
                Memory,
                0,
                Descriptor.SizeInBytes,
                0,
                &destination
            );

            if (mapResult != Result.Success)
                throw new InvalidOperationException($"{LogCategory}:{LogContext} Failed to map buffer memory: {mapResult}");

            fixed (byte* source = data)
            {
                System.Buffer.MemoryCopy(
                    source,
                    destination,
                    Descriptor.SizeInBytes,
                    Descriptor.SizeInBytes
                );
            }

            _vkApi.UnmapMemory(_vkDevice, Memory);

            _logger.Debug(
                LogCategory,
                LogContext,
                $"Created VulkanBuffer for {Descriptor.Kind} with {Descriptor.SizeInBytes} bytes."
            );
        }

        private uint FindMemoryType(uint typeFilter, MemoryPropertyFlags properties)
        {
            _vkApi.GetPhysicalDeviceMemoryProperties(_vkPhysicalDevice, out PhysicalDeviceMemoryProperties memoryProperties);

            for (uint index = 0; index < memoryProperties.MemoryTypeCount; index++)
            {
                bool supported     = (typeFilter & (1u << (int)index)) != 0;
                bool hasProperties = (memoryProperties.MemoryTypes[(int)index].PropertyFlags & properties) == properties;

                if (supported && hasProperties)
                    return index;
            }

            throw new InvalidOperationException($"{LogCategory}:{LogContext} No suitable Vulkan memory type found.");
        }

        public override void Dispose()
        {
            if (_isDisposed)
                return;

            if (Memory.Handle != 0)
                _vkApi.FreeMemory(
                    _vkDevice,
                    Memory,
                    null
            );

            if (Handle.Handle != 0)
                _vkApi.DestroyBuffer(
                    _vkDevice,
                    Handle,
                    null
            );

            _isDisposed = true;
        }
    }
}
