using Silk.NET.Vulkan;

using System;

using TKingEngine.Abstractions.Engine.Infrastructure.Graphics.Vertex;

using Buffer = Silk.NET.Vulkan.Buffer;

namespace TKingEngine.Infrastructure.Graphics.Vulkan.Resources.VKVertex
{
    public sealed unsafe class VulkanVertexBuffer : IDisposable
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        private readonly Vk vkApi;
        private readonly Device vkDevice;

        // ════════════════════════════════════════════════════════════
        // PUBLIC / PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// 
        /// </summary>
        public Buffer Buffer;

        /// <summary>
        /// 
        /// </summary>
        public DeviceMemory Memory;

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
            this.vkApi    = vkApi;
            this.vkDevice = vkDevice;

            ulong size = (ulong)(vertices.Length * sizeof(Vertex));

            // ═══ 1. Buffer erstellen
            BufferCreateInfo bufferInfo = new()
            {
                SType = StructureType.BufferCreateInfo,
                Size = size,
                Usage = BufferUsageFlags.VertexBufferBit,
                SharingMode = SharingMode.Exclusive
            };

            vkApi.CreateBuffer(vkDevice, bufferInfo, null, out Buffer);

            // ═══ 2. Memory Requirements
            vkApi.GetBufferMemoryRequirements(vkDevice, Buffer, out MemoryRequirements memoryRequirements);

            // ═══ 3. Memory Type finden (HOST_VISIBLE für Upload)
            uint memoryTypeIndex = FindMemoryType(
                vkApi,
                physicalDevice,
                memoryRequirements.MemoryTypeBits,
                MemoryPropertyFlags.HostVisibleBit | MemoryPropertyFlags.HostCoherentBit
            );

            MemoryAllocateInfo memoryAllocateInfo = new()
            {
                SType = StructureType.MemoryAllocateInfo,
                AllocationSize = memoryRequirements.Size,
                MemoryTypeIndex = memoryTypeIndex
            };

            vkApi.AllocateMemory(vkDevice, memoryAllocateInfo, null, out Memory);

            // ═══ 4. Bind
            vkApi.BindBufferMemory(vkDevice, Buffer, Memory, 0);

            // ═══ 5. Upload
            void* data;
            vkApi.MapMemory(vkDevice, Memory, 0, size, 0, &data);
            vertices.CopyTo(new Span<Vertex>(data, vertices.Length));
            vkApi.UnmapMemory(vkDevice, Memory);
        }

        public void Dispose()
        {
            vkApi.DestroyBuffer(vkDevice, Buffer, null);
            vkApi.FreeMemory(vkDevice, Memory, null);
        }

        private static uint FindMemoryType(
            Vk vkApi,
            PhysicalDevice physicalDevice,
            uint typeFilter,
            MemoryPropertyFlags properties
            )
        {
            vkApi.GetPhysicalDeviceMemoryProperties(physicalDevice, out PhysicalDeviceMemoryProperties memoryProperties);

            for (uint i = 0; i < memoryProperties.MemoryTypeCount; i++)
            {
                if ((typeFilter & (1 << (int)i)) != 0 &&
                    (memoryProperties.MemoryTypes[(int)i].PropertyFlags & properties) == properties) ;
                {
                    return i;
                }
            }

            throw new Exception("No suitable memory type found.");
        }

    }
}