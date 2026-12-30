using Silk.NET.Vulkan;

using VkDeviceHandle = Silk.NET.Vulkan.Device;

namespace TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkMemory
{
    /// <summary>
    ///     A single <c>VkDeviceMemory</c> allocation subdivided into smaller suballocations via a
    ///     sorted free-list with coalescing.
    /// </summary>
    /// <remarks>
    ///     Host-visible blocks are persistently mapped for the duration of their lifetime.
    ///     Callers interact with this class only through <see cref="VulkanMemoryAllocator"/>.
    /// </remarks>
    internal sealed unsafe class VulkanMemoryBlock : IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly Vk             _vkApi;
        private readonly VkDeviceHandle _vkDevice;

        // Free ranges sorted ascending by offset for O(n) first-fit and coalescing.
        private readonly List<(ulong Offset, ulong Size)> _freeRanges = new();
        private          bool                             _isDisposed;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public DeviceMemory Memory          { get; }
        public ulong        TotalSize       { get; }
        public uint         MemoryTypeIndex { get; }
        public bool         IsHostVisible   { get; }

        /// <summary>
        ///     Pointer to the start of the persistently mapped range.
        ///     <see langword="null"/> when <see cref="IsHostVisible"/> is <see langword="false"/>.
        /// </summary>
        public void* MappedPointer { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public VulkanMemoryBlock(
            Vk             vkApi,
            VkDeviceHandle vkDevice,
            DeviceMemory   memory,
            ulong          totalSize,
            uint           memoryTypeIndex,
            bool           isHostVisible,
            void*          mappedPointer
            )
        {
            _vkApi    = vkApi;
            _vkDevice = vkDevice;

            Memory          = memory;
            TotalSize       = totalSize;
            MemoryTypeIndex = memoryTypeIndex;
            IsHostVisible   = isHostVisible;
            MappedPointer   = mappedPointer;

            _freeRanges.Add((0, totalSize));
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // ALLOCATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     Attempts to carve a suballocation of <paramref name="size"/> bytes aligned to
        ///     <paramref name="alignment"/> out of this block using first-fit.
        /// </summary>
        public bool TryAllocate(
            ulong                   size,
            ulong                   alignment,
            out VulkanSuballocation suballocation
            )
        {
            for (int i = 0; i < _freeRanges.Count; i++)
            {
                (ulong rangeOffset, ulong rangeSize) = _freeRanges[i];
                ulong alignedOffset = AlignUp(rangeOffset, alignment);
                ulong requiredEnd   = alignedOffset + size;

                if (requiredEnd > rangeOffset + rangeSize)
                    continue;

                // Remove the chosen free range; re-insert left and right remainders.
                _freeRanges.RemoveAt(i);

                int insertAt = i;
                if (alignedOffset > rangeOffset)
                {
                    InsertAt(
                        insertAt,
                        rangeOffset,
                        alignedOffset - rangeOffset
                        );
                    insertAt++;
                }

                ulong rightOffset = alignedOffset + size;
                ulong rightSize   = rangeOffset + rangeSize - rightOffset;
                if (rightSize > 0)
                    InsertAt(
                        insertAt,
                        rightOffset,
                        rightSize
                        );

                suballocation = new VulkanSuballocation
                {
                    Memory          = Memory,
                    Offset          = alignedOffset,
                    Size            = size,
                    MemoryTypeIndex = MemoryTypeIndex,
                    IsHostVisible   = IsHostVisible,
                    MappedPointer   = IsHostVisible ? (byte*)MappedPointer + alignedOffset : null
                };

                return true;
            }

            suballocation = default;

            return false;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DEALLOCATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     Returns a previously allocated region to the free list and coalesces adjacent
        ///     free ranges.
        /// </summary>
        public void Free(in VulkanSuballocation suballocation)
        {
            ulong freeOffset = suballocation.Offset;
            ulong freeSize   = suballocation.Size;

            // Find insertion point (list is sorted ascending by offset).
            int insertIndex = 0;
            while (insertIndex < _freeRanges.Count && _freeRanges[insertIndex].Offset < freeOffset)
                insertIndex++;

            _freeRanges.Insert(insertIndex, (freeOffset, freeSize));

            // Coalesce with next range.
            if (insertIndex + 1 < _freeRanges.Count)
            {
                (ulong nextOffset, ulong nextSize) = _freeRanges[insertIndex + 1];
                (ulong curOffset, ulong curSize)  = _freeRanges[insertIndex];
                if (curOffset + curSize == nextOffset)
                {
                    _freeRanges[insertIndex] = (curOffset, curSize + nextSize);
                    _freeRanges.RemoveAt(insertIndex + 1);
                }
            }

            // Coalesce with previous range.
            if (insertIndex > 0)
            {
                (ulong prevOffset, ulong prevSize) = _freeRanges[insertIndex - 1];
                (ulong curOffset, ulong curSize)  = _freeRanges[insertIndex];
                if (prevOffset + prevSize == curOffset)
                {
                    _freeRanges[insertIndex - 1] = (prevOffset, prevSize + curSize);
                    _freeRanges.RemoveAt(insertIndex);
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

            if (IsHostVisible && MappedPointer != null)
                _vkApi.UnmapMemory(_vkDevice, Memory);

            if (Memory.Handle != 0)
                _vkApi.FreeMemory(
                    _vkDevice,
                    Memory,
                    null
                    );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPERS
        // ════════════════════════════════════════════════════════════════════════════════
        private void InsertAt(
            int   position,
            ulong offset,
            ulong size
            )
        {
            position = Math.Clamp(
                position,
                0,
                _freeRanges.Count
                );
            _freeRanges.Insert(position, (offset, size));
        }

        private static ulong AlignUp(ulong value, ulong alignment)
            => alignment <= 1 ? value : (value + alignment - 1) & ~(alignment - 1);
    }
}
