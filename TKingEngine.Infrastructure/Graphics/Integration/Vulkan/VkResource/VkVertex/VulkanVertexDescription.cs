using Silk.NET.Vulkan;

using TKingEngine.API.Module.Mesh.Element;
using TKingEngine.API.Module.Mesh.Element.Format;

using TKingEngine.Neutral.Graphics.Pipeline;

namespace TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkResource.VkVertex
{
    /// <summary>
    ///     Translates the neutral graphics vertex layout into Vulkan vertex-input descriptions.
    /// </summary>
    /// <remarks>
    ///     All elements are placed in Vulkan binding slot 0 (single interleaved vertex buffer).
    ///     The <see cref="GetAttributeDescriptions"/> method returns a pre-allocated array without
    ///     any LINQ overhead; it is called once per pipeline variant, not per draw.
    /// </remarks>
    internal static class VulkanVertexDescription
    {
        public static VertexInputBindingDescription GetBindingDescription(GraphicsVertexLayout layout)
        {
            ArgumentNullException.ThrowIfNull(layout);

            return new VertexInputBindingDescription
            {
                Binding   = 0,
                Stride    = checked((uint)layout.Stride),
                InputRate = layout.InputRate switch
                {
                    GraphicsVertexInputRate.Instance => VertexInputRate.Instance,
                    _ => VertexInputRate.Vertex
                }
            };
        }

        public static VertexInputAttributeDescription[] GetAttributeDescriptions(GraphicsVertexLayout layout)
        {
            ArgumentNullException.ThrowIfNull(layout);

            IReadOnlyList<MeshVertexElement> elements = layout.Elements;
            int count = elements.Count;
            var descriptions = new VertexInputAttributeDescription[count];

            for (int i = 0; i < count; i++)
            {
                MeshVertexElement element = elements[i];
                descriptions[i] = new VertexInputAttributeDescription
                {
                    Binding  = 0,
                    Location = element.Location,
                    Format   = ToVulkanFormat(element),
                    Offset   = checked((uint)element.Offset)
                };
            }

            return descriptions;
        }

        private static Format ToVulkanFormat(MeshVertexElement element)
            => (element.Format, element.ComponentCount) switch
            {
                // ── Float32 ─────────────────────────────────────────────────────
                (MeshVertexElementFormat.Float32, 1) => Format.R32Sfloat,
                (MeshVertexElementFormat.Float32, 2) => Format.R32G32Sfloat,
                (MeshVertexElementFormat.Float32, 3) => Format.R32G32B32Sfloat,
                (MeshVertexElementFormat.Float32, 4) => Format.R32G32B32A32Sfloat,

                // ── UInt32 ──────────────────────────────────────────────────────
                (MeshVertexElementFormat.UInt32, 1) => Format.R32Uint,
                (MeshVertexElementFormat.UInt32, 2) => Format.R32G32Uint,
                (MeshVertexElementFormat.UInt32, 3) => Format.R32G32B32Uint,
                (MeshVertexElementFormat.UInt32, 4) => Format.R32G32B32A32Uint,

                // ── Int32 ───────────────────────────────────────────────────────
                (MeshVertexElementFormat.Int32, 1) => Format.R32Sint,
                (MeshVertexElementFormat.Int32, 2) => Format.R32G32Sint,
                (MeshVertexElementFormat.Int32, 3) => Format.R32G32B32Sint,
                (MeshVertexElementFormat.Int32, 4) => Format.R32G32B32A32Sint,

                // ── Float16 ─────────────────────────────────────────────────────
                (MeshVertexElementFormat.Float16, 1) => Format.R16Sfloat,
                (MeshVertexElementFormat.Float16, 2) => Format.R16G16Sfloat,
                (MeshVertexElementFormat.Float16, 3) => Format.R16G16B16Sfloat,
                (MeshVertexElementFormat.Float16, 4) => Format.R16G16B16A16Sfloat,

                // ── UInt16 ──────────────────────────────────────────────────────
                (MeshVertexElementFormat.UInt16, 1) => Format.R16Uint,
                (MeshVertexElementFormat.UInt16, 2) => Format.R16G16Uint,
                (MeshVertexElementFormat.UInt16, 3) => Format.R16G16B16Uint,
                (MeshVertexElementFormat.UInt16, 4) => Format.R16G16B16A16Uint,

                // ── Int16 ───────────────────────────────────────────────────────
                (MeshVertexElementFormat.Int16, 1) => Format.R16Sint,
                (MeshVertexElementFormat.Int16, 2) => Format.R16G16Sint,
                (MeshVertexElementFormat.Int16, 3) => Format.R16G16B16Sint,
                (MeshVertexElementFormat.Int16, 4) => Format.R16G16B16A16Sint,

                // ── UInt16Normalized ────────────────────────────────────────────
                (MeshVertexElementFormat.UInt16Normalized, 1) => Format.R16Unorm,
                (MeshVertexElementFormat.UInt16Normalized, 2) => Format.R16G16Unorm,
                (MeshVertexElementFormat.UInt16Normalized, 3) => Format.R16G16B16Unorm,
                (MeshVertexElementFormat.UInt16Normalized, 4) => Format.R16G16B16A16Unorm,

                // ── Int16Normalized ─────────────────────────────────────────────
                (MeshVertexElementFormat.Int16Normalized, 1) => Format.R16SNorm,
                (MeshVertexElementFormat.Int16Normalized, 2) => Format.R16G16SNorm,
                (MeshVertexElementFormat.Int16Normalized, 3) => Format.R16G16B16SNorm,
                (MeshVertexElementFormat.Int16Normalized, 4) => Format.R16G16B16A16SNorm,

                // ── UInt8 ───────────────────────────────────────────────────────
                (MeshVertexElementFormat.UInt8, 1) => Format.R8Uint,
                (MeshVertexElementFormat.UInt8, 2) => Format.R8G8Uint,
                (MeshVertexElementFormat.UInt8, 3) => Format.R8G8B8Uint,
                (MeshVertexElementFormat.UInt8, 4) => Format.R8G8B8A8Uint,

                // ── Int8 ────────────────────────────────────────────────────────
                (MeshVertexElementFormat.Int8, 1) => Format.R8Sint,
                (MeshVertexElementFormat.Int8, 2) => Format.R8G8Sint,
                (MeshVertexElementFormat.Int8, 3) => Format.R8G8B8Sint,
                (MeshVertexElementFormat.Int8, 4) => Format.R8G8B8A8Sint,

                // ── UInt8Normalized ─────────────────────────────────────────────
                (MeshVertexElementFormat.UInt8Normalized, 1) => Format.R8Unorm,
                (MeshVertexElementFormat.UInt8Normalized, 2) => Format.R8G8Unorm,
                (MeshVertexElementFormat.UInt8Normalized, 3) => Format.R8G8B8Unorm,
                (MeshVertexElementFormat.UInt8Normalized, 4) => Format.R8G8B8A8Unorm,

                // ── Int8Normalized ──────────────────────────────────────────────
                (MeshVertexElementFormat.Int8Normalized, 1) => Format.R8SNorm,
                (MeshVertexElementFormat.Int8Normalized, 2) => Format.R8G8SNorm,
                (MeshVertexElementFormat.Int8Normalized, 3) => Format.R8G8B8SNorm,
                (MeshVertexElementFormat.Int8Normalized, 4) => Format.R8G8B8A8SNorm,

                _ => throw new ArgumentOutOfRangeException(nameof(element),
                    $"Unsupported format {element.Format} with {element.ComponentCount} " +
                    $"component(s) for semantic '{element.Semantic}'.")
            };
    }
}
