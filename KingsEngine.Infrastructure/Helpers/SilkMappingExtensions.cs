using A = TKingEngine.Abstractions.Math;
using S = Silk.NET.Maths;

namespace TKingEngine.Infrastructure.Helpers
{
    internal static class SilkMappingExtensions
    {
        // ════════════════════════════════════════════════════════════
        // VECTOR2D
        // ════════════════════════════════════════════════════════════
        public static S.Vector2D<float> ToSilk(this A.Vec2D v)
            => new S.Vector2D<float>(v.X, v.Y);

        // ════════════════════════════════════════════════════════════
        // VECTOR3D
        // ════════════════════════════════════════════════════════════
        public static S.Vector3D<float> ToSilk(this A.Vec3D v)
            => new S.Vector3D<float>(v.X, v.Y, v.Z);

        // ════════════════════════════════════════════════════════════
        // VECTOR4D
        // ════════════════════════════════════════════════════════════
        public static S.Vector4D<float> ToSilk(this A.Vec4D v)
            => new S.Vector4D<float>(v.X, v.Y, v.Z, v.W);

        // ════════════════════════════════════════════════════════════
        // MATRIX4X4
        // ════════════════════════════════════════════════════════════
        public static S.Matrix4X4<float> ToSilk(this A.Mat4X4 m)
            => new S.Matrix4X4<float>(
                m.M11, m.M12, m.M13, m.M14,
                m.M21, m.M22, m.M23, m.M24,
                m.M31, m.M32, m.M33, m.M34,
                m.M41, m.M42, m.M43, m.M44
            );

        // ════════════════════════════════════════════════════════════
        // QUATERNION
        // ════════════════════════════════════════════════════════════
        public static S.Quaternion<float> ToSilk(this A.Quaternion q)
            => new S.Quaternion<float>(q.X, q.Y, q.Z, q.W);
    }
}