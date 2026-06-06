using Silk.NET.Vulkan;

using System;

using TKingEngine.Abstractions.Engine.Infrastructure.Graphics.Vertex;

using Buffer = Silk.NET.Vulkan.Buffer;

namespace TKingEngine.Infrastructure.Graphics.Vulkan.Resources.Buffers.VertexBuffer
{
    public sealed unsafe class VulkanVertexBuffer : IDisposable
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        private readonly Vk vkApi;
        private readonly Device vkDevice;
        private readonly PhysicalDevice physicalDevice;

        // ════════════════════════════════════════════════════════════
        // PUBLIC / PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// 
        /// </summary>
        public Buffer Buffer { get; private set; }

        /// <summary>
        /// 
        /// </summary>
        public DeviceMemory Memory { get; private set; }

        public ulong Size { get; }

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        public VulkanVertexBuffer(
            Vk                   vkApi,
            Device               vkDevice,
            PhysicalDevice       physicalDevice,
            ReadOnlySpan<Vertex> vertices
            )
        {
            this.vkApi          = vkApi;
            this.vkDevice       = vkDevice;
            this.physicalDevice = physicalDevice;

            Size = (ulong)(vertices.Length * sizeof(Vertex));

            // ═══ 1. Buffer erstellen
            BufferCreateInfo bufferCreateInfo = new()
            {
                SType       = StructureType.BufferCreateInfo,
                Size        = Size,
                Usage       = BufferUsageFlags.VertexBufferBit,
                SharingMode = SharingMode.Exclusive
            };

            if (vkApi.CreateBuffer(vkDevice, ref bufferCreateInfo, null, out Buffer buffer) != Result.Success)
                throw new Exception("Failed to create Vertex Buffer");

            Buffer = buffer;

            // ═══ 2. Memory Requirements
            vkApi.GetBufferMemoryRequirements(vkDevice, Buffer, out MemoryRequirements memoryRequirements);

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

            if (vkApi.AllocateMemory(vkDevice, ref memoryAllocateInfo, null, out DeviceMemory memory) != Result.Success)
                throw new Exception("Failed to allocate Vertex Buffer memory");

            Memory = memory;

            // ═══ 4. Bind
            vkApi.BindBufferMemory(vkDevice, Buffer, Memory, 0);

            // ═══ 5. Upload
            void* mapped;

            if (vkApi.MapMemory(vkDevice, Memory, 0, Size, 0, &mapped) != Result.Success)
                throw new Exception("Failed to map Vertex Buffer memory");

            var span = new Span<Vertex>(mapped, vertices.Length);
            vertices.CopyTo(span);

            vkApi.UnmapMemory(vkDevice, Memory);
        }

        // ════════════════════════════════════════════════════════════
        // MEMORY TYPE SELECTION
        // ════════════════════════════════════════════════════════════
        private static uint FindMemoryType(
            uint typeFilter,
            MemoryPropertyFlags properties,
            Vk                  vkApi,
            PhysicalDevice      physicalDevice
            )
        {
            vkApi.GetPhysicalDeviceMemoryProperties(
                physicalDevice,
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

            throw new Exception("No suitable memory type found.");
        }

        private uint FindMemoryType(uint typeFilter, MemoryPropertyFlags properties)
        {
            return FindMemoryType(typeFilter, properties, vkApi, physicalDevice);
        }

        // ════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════
        public void Dispose()
        {
            if (Buffer.Handle != 0)
                vkApi.DestroyBuffer(vkDevice, Buffer, null);

            if (Memory.Handle != 0)
                vkApi.FreeMemory(vkDevice, Memory, null);
        }
    }
}