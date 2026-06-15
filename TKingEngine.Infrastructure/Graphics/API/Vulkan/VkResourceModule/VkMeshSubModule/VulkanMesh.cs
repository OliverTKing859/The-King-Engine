using System;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkResourceModule.VkVertexBufferSubModule;

namespace TKingEngine.Infrastructure.Graphics.API.Vulkan.VkResourceModule.VkMeshSubModule
{
    /// <summary>
    ///     Represents a renderable mesh resource.
    ///
    ///     A mesh owns the vertex buffer containing the GPU vertex data
    ///     and exposes the total vertex count required for draw calls.
    /// </summary>
    /// <remarks>
    ///     This version supports vertex-only rendering.
    ///
    ///     Future versions may additionally own:
    ///     <list type="bullet">
    ///         <item><description>Index buffers</description></item>
    ///         <item><description>Material references</description></item>
    ///         <item><description>Bounding volumes</description></item>
    ///         <item><description>Multiple sub-meshes</description></item>
    ///     </list>
    /// </remarks>
    public sealed class VulkanMesh : IDisposable
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Disposal guard
        private bool isDisposed;

        // ════════════════════════════════════════════════════════════
        // PUBLIC PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Gets the GPU vertex buffer that stores the mesh vertex data.
        /// </summary>
        public VulkanVertexBuffer VertexBuffer { get; }
        /// <summary>
        ///     Gets the total number of vertices contained in the mesh.
        /// </summary>
        /// <remarks>
        ///     Used when issuing non-indexed draw calls.
        /// </remarks>
        public uint               VertexCount  { get; }

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initializes a new instance of <see cref="VulkanMesh"/>.
        /// </summary>
        /// <param name="vertexBuffer">
        ///     GPU vertex buffer containing the mesh geometry.
        /// </param>
        /// <param name="vertexCount">
        ///     Total number of vertices stored in the vertex buffer.
        /// </param>
        /// <exception cref="ArgumentNullException">
        ///     Thrown when <paramref name="vertexBuffer"/> is null.
        /// </exception>
        public VulkanMesh(
            VulkanVertexBuffer vertexBuffer,
            uint               vertexCount
            )
        {
            VertexBuffer = vertexBuffer
                ?? throw new ArgumentNullException(nameof(vertexBuffer));

            VertexCount  = vertexCount;
        }

        // ════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Dispose()
        {
            if (isDisposed)
                return;

            VertexBuffer.Dispose();

            isDisposed = true;
        }

        // ════════════════════════════════════════════════════════════
        // ═══ TODO:
        //
        // ═══ Index Buffer Support
        // ═══ Indexed rendering for reduced vertex duplication.
        //
        // ═══ Material Binding
        // ═══ Associate meshes with engine materials.
        //
        // ═══ Sub-Mesh Support
        // ═══ Multiple draw ranges per mesh.
        //
        // ═══ Bounding Volumes
        // ═══ AABB and bounding sphere generation.
        //
        // ═══ GPU Mesh Streaming
        // ═══ Dynamic mesh upload and updates.
        //
        // ═══ Instanced Rendering
        // ═══ Shared mesh geometry across many entities.
        // ════════════════════════════════════════════════════════════
    }
}
