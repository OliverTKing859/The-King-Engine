using TKingEngine.Abstractions.Engine.Math;
using A = TKingEngine.Abstractions.Engine.Math;
using S = Silk.NET.Maths;

namespace TKingEngine.Infrastructure.Helpers
{
    internal static class SilkMappingExtensions
    {
        // ════════════════════════════════════════════════════════════
        // VECTOR2D
        // ════════════════════════════════════════════════════════════
        public static S.Vector2D<int> ToSilk(this Vec2D<int> v)
            => new S.Vector2D<int>(v.X, v.Y);

        public static S.Vector2D<float> ToSilk(this Vec2D<float> v)
            => new S.Vector2D<float>(v.X, v.Y);

        public static Vec2D<int> ToAbstraction(this S.Vector2D<int> v)
            => new Vec2D<int>(v.X, v.Y);

        public static Vec2D<float> ToAbstraction(this S.Vector2D<float> v)
            => new Vec2D<float>(v.X, v.Y);

        // ════════════════════════════════════════════════════════════
        // VECTOR3D
        // ════════════════════════════════════════════════════════════
        public static S.Vector3D<int> ToSilk(this Vec3D<int> v)
            => new S.Vector3D<int>(v.X, v.Y, v.Z);

        public static S.Vector3D<float> ToSilk(this Vec3D<float> v)
            => new S.Vector3D<float>(v.X, v.Y, v.Z);

        public static Vec3D<int> ToAbstraction(this S.Vector3D<int> v)
            => new Vec3D<int>(v.X, v.Y, v.Z);

        public static Vec3D<float> ToAbstraction(this S.Vector3D<float> v)
            => new Vec3D<float>(v.X, v.Y, v.Z);

        // ════════════════════════════════════════════════════════════
        // VECTOR4D
        // ════════════════════════════════════════════════════════════
        public static S.Vector4D<int> ToSilk(this Vec4D<int> v)
            => new S.Vector4D<int>(v.X, v.Y, v.Z, v.W);

        public static S.Vector4D<float> ToSilk(this Vec4D<float> v)
            => new S.Vector4D<float>(v.X, v.Y, v.Z, v.W);

        public static Vec4D<int> ToAbstraction(this S.Vector4D<int> v)
            => new Vec4D<int>(v.X, v.Y, v.Z, v.W);

        public static Vec4D<float> ToAbstraction(this S.Vector4D<float> v)
            => new Vec4D<float>(v.X, v.Y, v.Z, v.W);

        // ════════════════════════════════════════════════════════════
        // MATRIX4X4
        // ════════════════════════════════════════════════════════════
        public static S.Matrix4X4<float> ToSilk(this Mat4X4 m)
            => new S.Matrix4X4<float>(
                m.M11, m.M12, m.M13, m.M14,
                m.M21, m.M22, m.M23, m.M24,
                m.M31, m.M32, m.M33, m.M34,
                m.M41, m.M42, m.M43, m.M44
            );

        // ════════════════════════════════════════════════════════════
        // QUATERNION
        // ════════════════════════════════════════════════════════════
        public static S.Quaternion<float> ToSilk(this Quaternion q)
            => new S.Quaternion<float>(q.X, q.Y, q.Z, q.W);
    }
}