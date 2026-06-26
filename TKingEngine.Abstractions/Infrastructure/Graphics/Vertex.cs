using System.Runtime.InteropServices;
using TKingEngine.Abstractions.Core.Math;

namespace TKingEngine.Abstractions.Infrastructure.Graphics
{
    [StructLayout(LayoutKind.Sequential)]
    public struct Vertex
    {
        public Vec2D Position;
        public Vec3D Color;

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
