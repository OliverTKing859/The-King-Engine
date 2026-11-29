using Silk.NET.Vulkan;

namespace TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkMemory
{
    /// <summary>
    ///     Represents a sub-allocated region within a <see cref="VulkanMemoryBlock"/>.
    /// </summary>
    /// <remarks>
    ///     Returned by <see cref="VulkanMemoryAllocator.Allocate"/> and must be returned
    ///     to the allocator via <see cref="VulkanMemoryAllocator.Free"/> when no longer needed.
    ///     If <see cref="IsHostVisible"/> is <see langword="true"/> the allocation is
    ///     persistently mapped and <see cref="MappedPointer"/> is valid for the entire suballocated range.
    /// </remarks>
    internal readonly unsafe struct VulkanSuballocation
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════

        /// <summary>The <c>VkDeviceMemory</c> handle that owns the region.</summary>
        public DeviceMemory Memory          { get; init; }

        /// <summary>Byte offset of this suballocation within <see cref="Memory"/>.</summary>
        public ulong        Offset          { get; init; }

        /// <summary>Size of this suballocation in bytes.</summary>
        public ulong        Size            { get; init; }

        /// <summary>Vulkan memory type index that identifies the memory tier.</summary>
        public uint         MemoryTypeIndex { get; init; }

        /// <summary>
        ///     Whether the underlying memory block is host-visible and persistently mapped.
        ///     When <see langword="true"/>, <see cref="MappedPointer"/> is a valid CPU pointer.
        /// </summary>
        public bool         IsHostVisible   { get; init; }

        /// <summary>
        ///     Pointer to the start of this suallocation's host-mapped range.
        ///     Valid only when <see cref="IsHostVisible"/> is <see langword="true"/>.
        /// </summary>
        public void*        MappedPointer   { get; init; }

        /// <summary><see langword="true"/> when this struct holds a valid allocation.</summary>
        public bool IsValid => Memory.Handle != 0;
    }
}
