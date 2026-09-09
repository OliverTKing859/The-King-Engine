using Silk.NET.Vulkan;
using VkDeviceHandle = global::Silk.NET.Vulkan.Device;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.Internal.Mesh.Data;

using Buffer = Silk.NET.Vulkan.Buffer;

namespace TKingEngine.Graphics.API.SilkNet.Vulkan.VkResource.VkVertexBuffer
{
    /// <summary>
    ///     📦 <b>Vulkan vertex buffer resource</b> managing native buffer creation,
    ///     host-visible memory allocation and initial vertex data upload.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Allocates native Vulkan buffers alongside host-visible backing memory, uploading vertex data directly
    ///         during construction and maintaining valid buffer state until explicit disposal.
    ///     </para>
    ///     <para>
    ///         <b>Memory Model & Optimization Strategy:</b>
    ///         <list type="bullet">
    ///             <item><description><i>Current Implementation: Uses host-visible, host-coherent memory for simplified synchronous transfers.</i></description></item>
    ///             <item><description><i>Future Target: Staging buffers, device-local memory allocation, and dedicated transfer queues.</i></description></item>
    ///         </list>
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="Vertex"/>
    ///         <seealso cref="IDisposable"/>
    ///     </para>
    /// </remarks>
    internal sealed unsafe class VulkanVertexBuffer : IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console Logger instance.</i></summary>
        private readonly        ILogger     logger;
        /// <summary>📦 <i>Logging Category for Vulkan operations.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Vulkan;
        /// <summary>🧭 <i>Logging Context identifier for vertex buffers.</i></summary>
        private static readonly string      LogContext  = "VertexBuffer";

        /// <summary>🛠️ <i>Silk.NET Vulkan API function table reference.</i></summary>
        private readonly Vk             vkApi;
        /// <summary>🔌 <i>Logical Vulkan device handling resource operations.</i></summary>
        private readonly VkDeviceHandle vkDevice;
        /// <summary>📼 <i>Physical GPU hardware handle for memory queries.</i></summary>
        private readonly PhysicalDevice vkPhysicalDevice;

        /// <summary>🔽 <i>Disposal status flag tracking resource teardown.</i></summary>
        private bool isDisposed;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 Native Vulkan handle representing the underlying vertex buffer object.</summary>
        public Buffer       Buffer { get; private set; }

        /// <summary>💿 Reserved GPU device memory backing the vertex buffer allocation.</summary>
        public DeviceMemory Memory { get; private set; }

        /// <summary>📋 Total memory size of the allocated vertex buffer expressed in bytes.</summary>
        public ulong Size { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // ═══ TODO:
        //
        // ═══ Staging Buffer Upload
        // ═══ Upload through transfer buffers into device-local memory.
        //
        // ═══ Device Local Vertex Buffers
        // ═══ High-performance GPU-only storage.
        //
        // ═══ Transfer Queue Support
        // ═══ Dedicated asynchronous resource uploads.
        //
        // ═══ Dynamic Vertex Buffers
        // ═══ Runtime mesh updates.
        //
        // ═══ Mesh Streaming
        // ═══ Partial buffer updates for large worlds.
        //
        // ═══ Memory Allocator Integration
        // ═══ Replace raw Vulkan allocations with allocator-based management.
        // ════════════════════════════════════════════════════════════════════════════════

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Constructs a new <see cref="VulkanVertexBuffer"/> and transfers contiguous vertex data to GPU memory.
        /// </summary>
        /// <param name="vkApi">🛠️ <i>Vulkan API entry point function bindings.</i></param>
        /// <param name="vkDevice">🔌 <i>Logical device instance creating GPU resources.</i></param>
        /// <param name="vkPhysicalDevice">📼 <i>Physical device handle providing memory capability metadata.</i></param>
        /// <param name="vertices">📐 <i>Contiguous span containing vertex structures to upload.</i></param>
        /// <param name="logger">🖨️ <i>Diagnostic logger for resource creation events.</i></param>
        /// <exception cref="InvalidOperationException">
        ///     Thrown when buffer creation, memory allocation, mapping, or memory type selection fails.
        /// </exception>
        public VulkanVertexBuffer(
            Vk                   vkApi,
            VkDeviceHandle       vkDevice,
            PhysicalDevice       vkPhysicalDevice,
            ReadOnlySpan<Vertex> vertices,
            ILogger              logger
            )
        {
            this.vkApi            = vkApi;
            this.vkDevice         = vkDevice;
            this.vkPhysicalDevice = vkPhysicalDevice;
            this.logger           = logger;

            Size = (ulong)(vertices.Length * sizeof(Vertex));

            // ═══ 1. Buffer erstellen
            BufferCreateInfo bufferCreateInfo = new()
            {
                SType       = StructureType.BufferCreateInfo,
                Size        = Size,
                Usage       = BufferUsageFlags.VertexBufferBit,
                SharingMode = SharingMode.Exclusive
            };

            Result bufferResult = vkApi.CreateBuffer(
                vkDevice,
                ref bufferCreateInfo,
                null,
                out Buffer buffer
            );

            if (bufferResult != Result.Success)
            {
                logger.Error(
                    LogCategory,
                    LogContext,
                    $"Failed to create Vertex Buffer: {bufferResult}"
                );

                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} Failed to create vertex buffer: {bufferResult}"
                );
            }

            Buffer = buffer;

            // ═══ 2. Memory Requirements
            vkApi.GetBufferMemoryRequirements(
                vkDevice,
                Buffer,
                out MemoryRequirements memoryRequirements
            );

            // ═══ 3. Memory Type finden (HOST_VISIBLE für Upload)
            uint memoryTypeIndex = FindMemoryType(
                memoryRequirements.MemoryTypeBits,
                MemoryPropertyFlags.HostVisibleBit |
                MemoryPropertyFlags.HostCoherentBit
            );

            MemoryAllocateInfo memoryAllocateInfo = new()
            {
                SType = StructureType.MemoryAllocateInfo,
                AllocationSize = memoryRequirements.Size,
                MemoryTypeIndex = memoryTypeIndex
            };

            Result allocateMemoryResult = vkApi.AllocateMemory(
                vkDevice,
                ref memoryAllocateInfo,
                null,
                out DeviceMemory memory
            );

            if (allocateMemoryResult != Result.Success)
            {
                logger.Error(
                    LogCategory,
                    LogContext,
                    $"Failed to allocate Vertex Buffer memory: {allocateMemoryResult}"
                );

                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} Failed to allocate Vertex Buffer memory: {allocateMemoryResult}"
                );
            }

            Memory = memory;

            // ═══ 4. Bind
            vkApi.BindBufferMemory(
                vkDevice,
                Buffer,
                Memory,
                0
            );

            // ═══ 5. Upload
            void* mapped;

            Result mapMemoryResult = vkApi.MapMemory(
                vkDevice,
                Memory,
                0,
                Size,
                0,
                &mapped
            );

            if (mapMemoryResult != Result.Success)
            {
                logger.Error(
                    LogCategory,
                    LogContext,
                    $"Failed to map Vertex Buffer memory: {mapMemoryResult}"
                );

                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} Failed to map Vertex Buffer memory: {mapMemoryResult}"
                );
            }

            var span = new Span<Vertex>(
                mapped,
                vertices.Length
            );

            vertices.CopyTo(span);

            vkApi.UnmapMemory(
                vkDevice,
                Memory
            );

            logger.Info(
                LogCategory,
                LogContext,
                $"Vertex buffer created successfully ({Size} bytes)."
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // MEMORY TYPE SELECTION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🛠️ Resolves the memory type index matching required memory flags and hardware filters.
        /// </summary>
        /// <param name="typeFilter">🚩 <i>Bitmask defining compatible memory types retrieved from GPU requirements.</i></param>
        /// <param name="properties">🚩 <i>Required Vulkan memory property flags.</i></param>
        /// <returns>Matching hardware memory index suitable for allocation.</returns>
        /// <exception cref="InvalidOperationException">Thrown when no compatible physical GPU memory type matches criteria.</exception>
        private uint FindMemoryType(
            uint                typeFilter,
            MemoryPropertyFlags properties
            )
        {
            vkApi.GetPhysicalDeviceMemoryProperties(
                vkPhysicalDevice,
                out PhysicalDeviceMemoryProperties memoryProperties
            );

            for (uint i = 0; i < memoryProperties.MemoryTypeCount; i++)
            {
                if ((typeFilter & (1u << (int)i)) != 0 &&
                    (memoryProperties.MemoryTypes[(int)i].PropertyFlags & properties) == properties)
                {
                    return i;
                }
            }

            logger.Error(
                LogCategory,
                LogContext,
                "No suitable memory type found."
            );

            throw new InvalidOperationException(
                $"{LogCategory}:{LogContext} No suitable memory type found."
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧹 Releases underlying Vulkan buffer handles and frees allocated GPU memory.
        /// </summary>
        public void Dispose()
        {
            if (isDisposed)
                return;

            if (Buffer.Handle != 0)
            {
                vkApi.DestroyBuffer(
                    vkDevice,
                    Buffer,
                    null
                );
            }

            if (Memory.Handle != 0)
            {
                vkApi.FreeMemory(
                    vkDevice,
                    Memory,
                    null
                );
            }

            Buffer = default;
            Memory = default;

            isDisposed = true;

            logger.Debug(
                LogCategory,
                LogContext,
                "Vertex buffer destroyed."
            );
        }
    }
}
