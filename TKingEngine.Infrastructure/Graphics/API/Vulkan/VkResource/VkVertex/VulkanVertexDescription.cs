using Silk.NET.Vulkan;

using System.Runtime.InteropServices;

using TKingEngine.Abstractions.Infrastructure.Graphics;

namespace TKingEngine.Infrastructure.Graphics.API.Vulkan.VkResource.VkVertex
{
    internal static class VulkanVertexDescription
    {
        public static VertexInputBindingDescription GetBindingDescription()
        {
            return new VertexInputBindingDescription
            {
                Binding   = 0,
                Stride    = (uint)Marshal.SizeOf<Vertex>(),
                InputRate = VertexInputRate.Vertex
            };
        }

        public static VertexInputAttributeDescription[] GetAttributeDescriptions()
        {
            return
            [
                new VertexInputAttributeDescription
                {
                    Binding = 0,
                    Location = 0,
                    Format = Format.R32G32Sfloat,
                    Offset = (uint)Marshal.OffsetOf<Vertex>(nameof(Vertex.Position))
                },

                new VertexInputAttributeDescription
                {
                    Binding = 0,
                    Location = 1,
                    Format = Format.R32G32B32Sfloat,
                    Offset = (uint)Marshal.OffsetOf<Vertex>(nameof(Vertex.Color))
                }
            ];
        }
    }
}
