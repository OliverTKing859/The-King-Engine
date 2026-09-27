using System.Runtime.InteropServices;

using TKingEngine.Mathematics.Albredo.Vector2;
using TKingEngine.Mathematics.Albredo.Vector3;

namespace TKingEngine.Internal.Mesh.Data
{
    /// <summary>
    ///     Minimal mesh-domain vertex payload used by the current legacy graphics path.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct Vertex
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        public Vec2 Position;

        public Vec3 Color;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public Vertex(
            Vec2 position,
            Vec3 color
            )
        {
            Position = position;
            Color    = color;
        }
    }
}
