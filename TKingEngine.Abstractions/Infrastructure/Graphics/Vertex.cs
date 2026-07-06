using System.Runtime.InteropServices;
using TKingEngine.Abstractions.Core.Mathematics;

namespace TKingEngine.Abstractions.Infrastructure.Graphics
{
    /// <summary>
    ///     📦 Represents a single vertex used in the rendering pipeline.
    ///     
    ///     <para>
    ///         Contains position and color data in GPU-compatible format.
    ///         This structure is designed for direct memory layout usage
    ///         in graphics APIs such as Vulkan or OpenGL.
    ///     </para>
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct Vertex
    {
        /// <summary>Vertex position in 2D space.</summary>
        public Vec2D Position;

        /// <summary>Vertex color value in RGB space.</summary>
        public Vec3D Color;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initializes a new instance of the <see cref="Vertex"/> struct.
        /// </summary>
        /// <param name="position">
        ///     Vertex position in 2D space.
        /// </param>
        /// <param name="color">
        ///     Vertex color in RGB space.
        /// </param>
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
