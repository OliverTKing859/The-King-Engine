using Silk.NET.Vulkan;

using TKingEngine.API.Module.Mesh.Element;
using TKingEngine.API.Module.Mesh.Element.Format;

using TKingEngine.Graphics.Pipeline;

namespace TKingEngine.Graphics.Integration.Vulkan.VkResource.VkVertex
{
    /// <summary>
    /// Translates the neutral graphics vertex layout into Vulkan descriptions.
    /// </summary>
    internal static class VulkanVertexDescription
    {
        public static VertexInputBindingDescription GetBindingDescription(GraphicsVertexLayout layout)
        {
            ArgumentNullException.ThrowIfNull(layout);

            return new VertexInputBindingDescription
            {
                Binding = 0,
                Stride = checked((uint)layout.Stride),
                InputRate = VertexInputRate.Vertex
            };
        }

        public static VertexInputAttributeDescription[] GetAttributeDescriptions(GraphicsVertexLayout layout)
        {
            ArgumentNullException.ThrowIfNull(layout);

            return layout.Elements
                .Select(element => new VertexInputAttributeDescription
                {
                    Binding = 0,
                    Location = element.Location,
                    Format = ToVulkanFormat(element),
                    Offset = checked((uint)element.Offset)
                })
                .ToArray();
        }

        private static Format ToVulkanFormat(MeshVertexElement element)
            => element.Format switch
            {
                MeshVertexElementFormat.Float32 => element.ComponentCount switch
                {
                    1 => Format.R32Sfloat,
                    2 => Format.R32G32Sfloat,
                    3 => Format.R32G32B32Sfloat,
                    4 => Format.R32G32B32A32Sfloat,
                    _ => ThrowUnsupportedComponentCount(element)
                },
                MeshVertexElementFormat.UInt32 => element.ComponentCount switch
                {
                    1 => Format.R32Uint,
                    2 => Format.R32G32Uint,
                    3 => Format.R32G32B32Uint,
                    4 => Format.R32G32B32A32Uint,
                    _ => ThrowUnsupportedComponentCount(element)
                },
                _ => throw new ArgumentOutOfRangeException(nameof(element.Format), element.Format, "Unsupported vertex element format.")
            };

        private static Format ThrowUnsupportedComponentCount(MeshVertexElement element)
            => throw new ArgumentOutOfRangeException(
                nameof(element.ComponentCount),
                element.ComponentCount,
                $"Unsupported component count for semantic '{element.Semantic}'.");
    }
}
