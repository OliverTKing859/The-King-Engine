using System.Runtime.InteropServices;

using TKingEngine.Mathematics.Albredo;

namespace TKingEngine.Abstractions.Infrastructure.Graphics
{
    /// <summary>
    ///     📐 <b>GPU-compatible vertex data structure</b> describing the memory layout
    ///     transferred into Vulkan vertex buffers.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Defines the interleaved vertex attributes used by the rendering pipeline.
    ///         The current layout contains positional and color data while allowing
    ///         future expansion with additional attributes such as normals or texture coordinates.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="Vec2D"/>
    ///         <seealso cref="Vec3D"/>
    ///     </para>
    /// </remarks>
    [StructLayout(LayoutKind.Sequential)]
    public struct Vertex
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🧮 Two-dimensional spatial coordinate vector of the vertex.</summary>
        public Vec2D Position;

        /// <summary>🧮 Color value representation in three-dimensional RGB color space.</summary>
        public Vec3D Color;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="Vertex"/> struct with spatial coordinates and color values.
        /// </summary>
        /// <param name="position">🧮 <i>Spatial position coordinates in 2D space.</i></param>
        /// <param name="color">🧮 <i>RGB color component representation.</i></param>
        public Vertex(
            Vec2D position,
            Vec3D color
            )
        {
            Position = position;
            Color    = color;
        }
    }
}
