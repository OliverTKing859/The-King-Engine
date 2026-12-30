using Silk.NET.Vulkan;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

using VkDeviceHandle = Silk.NET.Vulkan.Device;

namespace TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkMemory
{
    /// <summary>
    ///     Manages a pool of <see cref="VulkanMemoryBlock"/> instances per Vulkan memory type,
    ///     reducing driver-level <c>vkAllocateMemory</c> calls by suballocating from large blocks.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Device-local blocks are 64 MB each.  Host-visible blocks are 16 MB each.
    ///         New blocks are created on demand when existing blocks cannot satisfy a request.
    ///     </para>
    ///     <para>
    ///         Host-visible blocks are persistently mapped; suballocations expose a
    ///         <c>MappedPointer</c> for direct CPU writes.
    ///     </para>
    ///     <para>
    ///         This class is not thread-safe.  External synchronization is required when the
    ///         allocator is shared across threads.
    ///     </para>
    /// </remarks>
    internal sealed unsafe class VulkanMemoryAllocator : IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTANTS
        // ════════════════════════════════════════════════════════════════════════════════
        private const ulong DeviceLocalBlockSize = 64ul * 1024 * 1024;
        private const ulong HostVisibleBlockSize = 16ul * 1024 * 1024;

        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly        ILogger     _logger;
        private static readonly LogCategory LogCategory = LogCategory.Vulkan;
        private static readonly string      LogContext  = nameof(VulkanMemoryAllocator);

        private readonly Vk             _vkApi;
        private readonly VkDeviceHandle _vkDevice;
        private readonly PhysicalDevice _vkPhysicalDevice;

        private readonly Dictionary<uint, List<VulkanMemoryBlock>> _blocksByType = new();
        private          bool                                      _isDisposed;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public VulkanMemoryAllocator(
            Vk             vkApi,
            VkDeviceHandle vkDevice,
            PhysicalDevice vkPhysicalDevice,
            ILogger        logger
            )
        {
            _vkApi            = vkApi;
            _vkDevice         = vkDevice;
            _vkPhysicalDevice = vkPhysicalDevice;
            _logger           = logger;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // ALLOCATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     Suballocates a region satisfying <paramref name="requirements"/> with the given
        ///     <paramref name="requiredProperties"/>.
        /// </summary>
        public VulkanSuballocation Allocate(
            in MemoryRequirements requirements,
            MemoryPropertyFlags   requiredProperties
            )
        {
            uint memoryTypeIndex = FindMemoryType(requirements.MemoryTypeBits, requiredProperties);
            bool isHostVisible   = (requiredProperties & MemoryPropertyFlags.HostVisibleBit) != 0;
            ulong blockSize      = isHostVisible ? HostVisibleBlockSize : DeviceLocalBlockSize;
            ulong neededSize     = requirements.Size;

            if (!_blocksByType.TryGetValue(memoryTypeIndex, out List<VulkanMemoryBlock>? blocks))
            {
                blocks = new List<VulkanMemoryBlock>();
                _blocksByType[memoryTypeIndex] = blocks;
            }

            // Try to fit into an existing block.
            foreach (VulkanMemoryBlock block in blocks)
            {
                if (block.TryAllocate(
                    neededSize,
                    requirements.Alignment,
                    out VulkanSuballocation suballocation
                    ))
                    return suballocation;
            }

            // Create a new block large enough for this allocation.
            ulong newBlockSize = Math.Max(blockSize, neededSize + requirements.Alignment);
            VulkanMemoryBlock newBlock = CreateBlock(
                newBlockSize,
                memoryTypeIndex,
                isHostVisible
                );
            blocks.Add(newBlock);

            if (!newBlock.TryAllocate(
                neededSize,
                requirements.Alignment,
                out VulkanSuballocation result
                ))
                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} Failed to allocate {neededSize} bytes from a freshly created memory block."
                    );

            _logger.Debug(
                LogCategory,
                LogContext,
                $"Allocated {neededSize} bytes from memory type {memoryTypeIndex} (host-visible={isHostVisible})."
                );

            return result;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DEALLOCATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     Returns a suballocation to its owning block.
        ///     No-op if <paramref name="suballocation"/> is not valid.
        /// </summary>
        public void Free(in VulkanSuballocation suballocation)
        {
            if (!suballocation.IsValid)
                return;

            if (!_blocksByType.TryGetValue(suballocation.MemoryTypeIndex, out List<VulkanMemoryBlock>? blocks))
                return;

            foreach (VulkanMemoryBlock block in blocks)
            {
                if (block.Memory.Handle == suballocation.Memory.Handle)
                {
                    block.Free(suballocation);

                    return;
                }
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════════════════
        public void Dispose()
        {
            if (_isDisposed)
                return;

            _isDisposed = true;

            foreach (List<VulkanMemoryBlock> blocks in _blocksByType.Values)
                foreach (VulkanMemoryBlock block in blocks)
                    block.Dispose();

            _blocksByType.Clear();

            _logger.Debug(
                LogCategory,
                LogContext,
                "VulkanMemoryAllocator disposed."
                );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // BLOCK CREATION
        // ════════════════════════════════════════════════════════════════════════════════
        private VulkanMemoryBlock CreateBlock(
            ulong size,
            uint  memoryTypeIndex,
            bool  isHostVisible
            )
        {
            MemoryAllocateInfo allocInfo = new()
            {
                SType           = StructureType.MemoryAllocateInfo,
                AllocationSize  = size,
                MemoryTypeIndex = memoryTypeIndex
            };

            if (_vkApi.AllocateMemory(
                _vkDevice,
                ref allocInfo,
                null,
                out DeviceMemory memory
                ) != Result.Success)
                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} Failed to allocate Vulkan memory block of {size} bytes."
                    );

            void* mapped = null;
            if (isHostVisible)
            {
                if (_vkApi.MapMemory(
                    _vkDevice,
                    memory,
                    0,
                    size,
                    0,
                    &mapped
                    ) != Result.Success)
                {
                    _vkApi.FreeMemory(
                        _vkDevice,
                        memory,
                        null
                        );
                    throw new InvalidOperationException(
                        $"{LogCategory}:{LogContext} Failed to map host-visible memory block."
                        );
                }
            }

            _logger.Debug(
                LogCategory,
                LogContext,
                $"Created {(isHostVisible ? "host-visible" : "device-local")} memory block: {size / (1024 * 1024)} MB | TypeIndex={memoryTypeIndex}"
                );

            return new VulkanMemoryBlock(
                _vkApi,
                _vkDevice,
                memory,
                size,
                memoryTypeIndex,
                isHostVisible,
                mapped
                );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // MEMORY TYPE SELECTION
        // ════════════════════════════════════════════════════════════════════════════════
        private uint FindMemoryType(uint typeFilter, MemoryPropertyFlags required)
        {
            _vkApi.GetPhysicalDeviceMemoryProperties(_vkPhysicalDevice, out PhysicalDeviceMemoryProperties props);

            for (uint i = 0; i < props.MemoryTypeCount; i++)
            {
                bool typeSupported  = (typeFilter & (1u << (int)i)) != 0;
                bool propsMatch     = (props.MemoryTypes[(int)i].PropertyFlags & required) == required;

                if (typeSupported && propsMatch)
                    return i;
            }

            throw new InvalidOperationException(
                $"{LogCategory}:{LogContext} No Vulkan memory type satisfies the required properties."
                );
        }
    }
}
