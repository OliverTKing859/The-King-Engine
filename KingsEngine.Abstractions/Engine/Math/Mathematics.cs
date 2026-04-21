using System.Numerics;

namespace TKingEngine.Abstractions.Engine.Math
{
    // ════════════════════════════════════════════════════════════
    // VECTOR 2D
    // ════════════════════════════════════════════════════════════
    public readonly struct Vec2D<T>
        where T : INumber<T>
    {
        public readonly T X;
        public readonly T Y; 

        public Vec2D(T x, T y)
        {
            X = x;
            Y = y;
        }

        public static Vec2D<T> Zero => new(T.Zero, T.Zero);
        public static Vec2D<T> One => new(T.One, T.One);
        public static Vec2D<T> UnitX => new(T.One, T.Zero);
        public static Vec2D<T> UnitY => new(T.Zero, T.One);
    }

    // ════════════════════════════════════════════════════════════
    // VECTOR 3D
    // ════════════════════════════════════════════════════════════
    public readonly struct Vec3D<T>
        where T : struct
    {
        public readonly T X;
        public readonly T Y;
        public readonly T Z;

        public Vec3D(T x, T y, T z)
        {
            X = x;
            Y = y;
            Z = z;
        }
    }

    // ════════════════════════════════════════════════════════════
    // VECTOR 4D
    // ════════════════════════════════════════════════════════════
    public readonly struct Vec4D<T>
        where T : struct
    {
        public readonly T X;
        public readonly T Y;
        public readonly T Z;
        public readonly T W;

        public Vec4D(T x, T y, T z, T w)
        {
            X = x;
            Y = y;
            Z = z;
            W = w;
        }
    }

    // ════════════════════════════════════════════════════════════
    // MATRIX
    // ════════════════════════════════════════════════════════════
    public readonly struct Mat4X4
    {
        public readonly float M11;
        public readonly float M12;
        public readonly float M13;
        public readonly float M14;

        public readonly float M21;
        public readonly float M22;
        public readonly float M23;
        public readonly float M24;

        public readonly float M31;
        public readonly float M32;
        public readonly float M33;
        public readonly float M34;

        public readonly float M41;
        public readonly float M42;
        public readonly float M43;
        public readonly float M44;

        public Mat4X4(
            float m11, float m12, float m13, float m14,
            float m21, float m22, float m23, float m24,
            float m31, float m32, float m33, float m34,
            float m41, float m42, float m43, float m44
            )
        {
            M11 = m11; M12 = m12; M13 = m13; M14 = m14;
            M21 = m21; M22 = m22; M23 = m23; M24 = m24;
            M31 = m31; M32 = m32; M33 = m33; M34 = m34;
            M41 = m41; M42 = m42; M43 = m43; M44 = m44;
        }
    }

    // ════════════════════════════════════════════════════════════
    // QUATERNION
    // ════════════════════════════════════════════════════════════
    public readonly struct Quaternion
    {
        public readonly float X;
        public readonly float Y;
        public readonly float Z;
        public readonly float W;

        public Quaternion(float x, float y, float z, float w)
        {
            X = x;
            Y = y;
            Z = z;
            W = w;
        }
    }
}