using Silk.NET.Core.Native;
using Silk.NET.Vulkan;

using System;
using TKingEngine.Abstractions.Engine.Infrastructure.Logger;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.Resources;
using Buffer = Silk.NET.Vulkan.Buffer;

namespace TKingEngine.Infrastructure.Graphics.API.Vulkan.VkResourceModule.VkVertexBufferSubModule
{
    /// <summary>
    ///     Creates and owns a Vulkan vertex buffer together with its
    ///     backing device memory.
    ///
    ///     Vertex data is uploaded during construction and remains
    ///     available for rendering until the resource is disposed.
    /// </summary>
    /// <remarks>
    ///     Current implementation uses host-visible memory for simplicity.
    ///
    ///     Future versions should use:
    ///     <list type="bullet">
    ///         <item><description>Staging buffers</description></item>
    ///         <item><description>Device-local memory</description></item>
    ///         <item><description>Dedicated transfer queues</description></item>
    ///     </list>
    ///     for significantly improved rendering performance.
    /// </remarks>
    public sealed unsafe class VulkanVertexBuffer : IDisposable
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Console Logger
        private readonly        ILogger     logger;
        // ═══ Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Vulkan;
        // ═══ Logging Context
        private static readonly string      LogContext  = "VertexBuffer";

        // ═══ Silk.NET Vulkan API reference
        private readonly Vk             vkApi;
        // ═══ Logical device for swapchain creation
        private readonly Device         vkDevice;
        // ═══ Physical device used for capability queries
        private readonly PhysicalDevice vkPhysicalDevice;

        // ═══ Disposal guard
        private bool isDisposed;

        // ════════════════════════════════════════════════════════════
        // PUBLIC / PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Gets the native Vulkan vertex buffer handle.
        /// </summary>
        public Buffer       Buffer { get; private set; }

        /// <summary>
        ///     Gets the Vulkan device memory backing the vertex buffer.
        /// </summary>
        public DeviceMemory Memory { get; private set; }

        /// <summary>
        ///     Gets the total size of the vertex buffer in bytes.
        /// </summary>
        public ulong Size { get; }

        // ════════════════════════════════════════════════════════════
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
        // ════════════════════════════════════════════════════════════

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Creates a Vulkan vertex buffer and uploads the provided
        /// vertex data into GPU-accessible memory.
        /// </summary>
        /// <param name="vkApi">
        ///     Vulkan API entry point.
        /// </param>
        /// <param name="vkDevice">
        ///     Logical Vulkan device.
        /// </param>
        /// <param name="vkPhysicalDevice">
        ///     Physical Vulkan device used for memory selection.
        /// </param>
        /// <param name="vertices">
        ///     Vertex data to upload.
        /// </param>
        /// <param name="logger">
        ///     Engine logger.
        /// </param>
        /// <exception cref="InvalidOperationException">
        ///     Thrown when buffer creation, memory allocation,
        ///     memory mapping, or memory type selection fails.
        /// </exception>
        public VulkanVertexBuffer(
            Vk                   vkApi,
            Device               vkDevice,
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

        // ════════════════════════════════════════════════════════════
        // MEMORY TYPE SELECTION
        // ════════════════════════════════════════════════════════════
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

        // ════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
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