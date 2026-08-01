using Silk.NET.Vulkan;

using System.Runtime.InteropServices;

using TKingEngine.Abstractions.Infrastructure.Graphics;

namespace TKingEngine.Infrastructure.Graphics.API.Vulkan.VkResource.VkVertex
{
    /// <summary>
    ///     ⚙️ <b>Static Vulkan vertex layout resolver</b> translating the engine vertex memory layout
    ///     into Vulkan pipeline vertex input descriptions.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Constructs pipeline binding attributes specifying memory strides, input rates, and field offsets
    ///         to map the engine's C# <see cref="Vertex"/> memory layout into SPIR-V shader locations.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="Vertex"/>
    ///         <seealso cref="VertexInputBindingDescription"/>
    ///         <seealso cref="VertexInputAttributeDescription"/>
    ///     </para>
    /// </remarks>
    internal static class VulkanVertexDescription
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // BINDING DESCRIPTION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     📦 Generates the Vulkan vertex input binding description for binding target zero.
        /// </summary>
        /// <returns>Configured <see cref="VertexInputBindingDescription"/> detailing layout stride and vertex input rate.</returns>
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

        // ════════════════════════════════════════════════════════════════════════════════
        // ATTRIBUTE DESCRIPTION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧠 Configures shader attribute descriptions mapping positional and color data offsets.
        /// </summary>
        /// <returns>An array of <see cref="VertexInputAttributeDescription"/> elements covering position and color layout offsets.</returns>
        public static VertexInputAttributeDescription[] GetAttributeDescriptions()
        {
            return
            [
                new VertexInputAttributeDescription
                {
                    Binding  = 0,
                    Location = 0,

                    // ═══ Position is a 2D vector (x, y)
                    Format   = Format.R32G32Sfloat,
                    // ═══ Offset within the Vertex struct
                    Offset   = (uint)Marshal.OffsetOf<Vertex>(nameof(Vertex.Position))
                },

                new VertexInputAttributeDescription
                {
                    Binding  = 0,
                    Location = 1,

                    // ═══ Color is a 3D vector (r, g, b)
                    Format   = Format.R32G32B32Sfloat,
                    // ═══ Offset within the Vertex struct
                    Offset   = (uint)Marshal.OffsetOf<Vertex>(nameof(Vertex.Color))
                }
            ];
        }
    }
}
