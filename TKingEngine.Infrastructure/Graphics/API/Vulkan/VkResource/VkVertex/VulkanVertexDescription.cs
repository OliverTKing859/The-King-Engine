using Silk.NET.Vulkan;

using System.Runtime.InteropServices;

using TKingEngine.Abstractions.Infrastructure.Graphics;

namespace TKingEngine.Infrastructure.Graphics.API.Vulkan.VkResource.VkVertex
{
    /// <summary>
    ///     ⚙️ Provides Vulkan vertex input layout descriptions for pipeline configuration.
    ///     Defines binding and attribute mappings for the engine vertex structure.
    /// </summary>
    internal static class VulkanVertexDescription
    {
        // ════════════════════════════════════════════════════════════
        // BINDING DESCRIPTION
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     📦 Creates the vertex input binding description for the engine vertex layout.
        ///     Defines how vertex buffers are bound and consumed by the pipeline.
        /// </summary>
        /// <returns>
        ///     Vulkan binding description describing stride and input rate configuration.
        /// </returns>
        public static VertexInputBindingDescription GetBindingDescription()
        {
            return new VertexInputBindingDescription
            {
                Binding   = 0,

                // ═══ Size of a single vertex element in memory
                Stride = (uint)Marshal.SizeOf<Vertex>(),

                // ═══ Each vertex is consumed per-vertex (not per-instance)
                InputRate = VertexInputRate.Vertex
            };
        }

        // ════════════════════════════════════════════════════════════
        // ATTRIBUTE DESCRIPTION
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧠 Defines the vertex input attributes for shader stage consumption.
        ///     Maps vertex struct fields to shader locations.
        /// </summary>
        /// <returns>
        ///     Array of Vulkan attribute descriptions for position and color data.
        /// </returns>
        public static VertexInputAttributeDescription[] GetAttributeDescriptions()
        {
            return
            [
                new VertexInputAttributeDescription
                {
                    Binding = 0,
                    Location = 0,

                    // ═══ Position is a 2D vector (x, y)
                    Format = Format.R32G32Sfloat,
                    
                    // ═══ Offset within the Vertex struct
                    Offset = (uint)Marshal.OffsetOf<Vertex>(nameof(Vertex.Position))
                },

                new VertexInputAttributeDescription
                {
                    Binding = 0,
                    Location = 1,

                    // ═══ Color is a 3D vector (r, g, b)
                    Format = Format.R32G32B32Sfloat,

                    // ═══ Offset within the Vertex struct
                    Offset = (uint)Marshal.OffsetOf<Vertex>(nameof(Vertex.Color))
                }
            ];
        }
    }
}
