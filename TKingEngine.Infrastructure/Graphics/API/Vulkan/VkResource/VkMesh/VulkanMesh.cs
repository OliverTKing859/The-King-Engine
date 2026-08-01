using System;

using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkResource.VkVertexBuffer;

namespace TKingEngine.Infrastructure.Graphics.API.Vulkan.VkResource.VkMesh
{
    /// <summary>
    ///     🎲 <b>Renderable geometry container</b> combining vertex resources
    ///     with draw-related metadata.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Binds structural vertex data with operational draw metadata, managing underlying buffer lifetimes
    ///         and presenting required element counts for non-indexed rendering passes.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="VulkanVertexBuffer"/>
    ///         <seealso cref="IDisposable"/>
    ///     </para>
    /// </remarks>
    internal sealed class VulkanMesh : IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔽 <i>Disposal status flag tracking mesh resource state.</i></summary>
        private bool isDisposed;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 Backing GPU vertex buffer storing raw geometric mesh data.</summary>
        public VulkanVertexBuffer VertexBuffer { get; }
        /// <summary>🔢 Total count of vertices contained within the mesh for rendering.</summary>
        public uint               VertexCount  { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of <see cref="VulkanMesh"/> with backing buffer references and vertex counts.
        /// </summary>
        /// <param name="vertexBuffer">📦 <i>Allocated vertex buffer holding geometric data.</i></param>
        /// <param name="vertexCount">🔢 <i>Total number of vertices contained in the buffer.</i></param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="vertexBuffer"/> is null.</exception>
        public VulkanMesh(
            VulkanVertexBuffer vertexBuffer,
            uint               vertexCount
            )
        {
            VertexBuffer = vertexBuffer
                ?? throw new ArgumentNullException(nameof(vertexBuffer));

            VertexCount  = vertexCount;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧹 Disposes the associated vertex buffer and releases GPU mesh allocations.
        /// </summary>
        public void Dispose()
        {
            if (isDisposed)
                return;

            VertexBuffer.Dispose();

            isDisposed = true;
        }

        // ════════════════════════════════════════════════════════════════════════════════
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
        // ════════════════════════════════════════════════════════════════════════════════
    }
}
