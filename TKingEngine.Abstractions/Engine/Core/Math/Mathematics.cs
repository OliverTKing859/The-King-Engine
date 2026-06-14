using System.Numerics;
using System.Runtime.InteropServices;

namespace TKingEngine.Abstractions.Engine.Core.Math
{
    // ════════════════════════════════════════════════════════════
    // VECTOR 2D
    // ════════════════════════════════════════════════════════════
    /// <summary>
    /// Represents a 2D vector using 32-bit floating point values,
    /// designed for GPU memory layouts and Vulkan vertex data.
    /// </summary>
    /// <remarks>
    /// This struct is used for rendering data such as:
    /// - Vertex positions
    /// - Texture coordinates (UVs)
    /// - Screen-space coordinates
    ///
    /// It is a plain data structure (POD) and must remain
    /// memory-layout compatible with GPU expectations.
    /// </remarks>
    [StructLayout(LayoutKind.Sequential)]
    public struct Vec2D
    {
        public float X;
        public float Y;

        public Vec2D(float x, float y)
        {
            X = x;
            Y = y;
        }

        public static Vec2D Zero => new(0, 0);
    }

    /// <summary>
    /// Represents a generic 2D vector with numeric components.
    /// </summary>
    /// <typeparam name="T">
    /// The numeric type of the vector components.
    /// Must implement INumber&lt;T&gt;.
    /// </typeparam>
    /// <remarks>
    /// This type is used for CPU-side math operations such as:
    /// - Physics calculations
    /// - Gameplay logic
    /// - Procedural generation
    /// - General mathematical computations
    ///
    /// It is not intended for direct GPU usage.
    /// </remarks>
    public readonly struct Vec2D<T>
        where T : INumber<T>
    {
        /// <summary>
        /// The X component.
        /// </summary>
        public readonly T X;

        /// <summary>
        /// The Y component.
        /// </summary>
        public readonly T Y;

        /// <summary>
        /// Initializes a new instance of the <see cref="Vec2D{T}"/> struct.
        /// </summary>
        public Vec2D(T x, T y)
        {
            X = x;
            Y = y;
        }

        // ════════════════════════════════════════════════════════════
        // STATIC CONSTANTS
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Represents a vector with all components set to zero.
        /// </summary>
        public static Vec2D<T> Zero => new(T.Zero, T.Zero);

        /// <summary>
        /// Represents a vector with all components set to one.
        /// </summary>
        public static Vec2D<T> One => new(T.One, T.One);

        /// <summary>
        /// Unit vector pointing along the X-axis.
        /// </summary>
        public static Vec2D<T> UnitX => new(T.One, T.Zero);

        /// <summary>
        /// Unit vector pointing along the Y-axis.
        /// </summary>
        public static Vec2D<T> UnitY => new(T.Zero, T.One);

        // ════════════════════════════════════════════════════════════
        // CORE OPERATIONS (IMMUTABLE STYLE)
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Returns a new vector with added values.
        /// </summary>
        public Vec2D<T> Add(Vec2D<T> other)
            => new(X + other.X, Y + other.Y);

        /// <summary>
        /// Returns a new vector with subtracted values.
        /// </summary>
        public Vec2D<T> Sub(Vec2D<T> other)
            => new(X - other.X, Y - other.Y);

        /// <summary>
        /// Returns a scaled vector.
        /// </summary>
        public Vec2D<T> Scale(T scalar)
            => new(X * scalar, Y * scalar);

        /// <summary>
        /// Adds two vectors component-wise.
        /// </summary>
        public static Vec2D<T> operator +(Vec2D<T> a, Vec2D<T> b)
            => new(a.X + b.X, a.Y + b.Y);

        /// <summary>
        /// Subtracts two vectors component-wise.
        /// </summary>
        public static Vec2D<T> operator -(Vec2D<T> a, Vec2D<T> b)
            => new(a.X - b.X, a.Y - b.Y);

        /// <summary>
        /// Multiplies a vector by a scalar.
        /// </summary>
        public static Vec2D<T> operator *(Vec2D<T> a, T scalar)
            => new(a.X * scalar, a.Y * scalar);
    }

    // ════════════════════════════════════════════════════════════
    // VECTOR 3D
    // ════════════════════════════════════════════════════════════
    /// <summary>
    /// Represents a 3D vector using 32-bit floating point values,
    /// designed for GPU memory layouts and Vulkan vertex data.
    /// </summary>
    /// <remarks>
    /// This struct is used for rendering data such as:
    /// - Vertex colors
    /// - World positions
    /// - Normals and directions
    ///
    /// It is a plain data structure (POD) and must remain
    /// memory-layout compatible with GPU expectations.
    /// </remarks>
    public struct Vec3D
    {
        public float X;
        public float Y;
        public float Z;

        public Vec3D(float x, float y, float z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public static Vec3D Zero => new(0, 0, 0);
    }

    /// <summary>
    /// Represents a generic 3D vector with numeric components.
    /// </summary>
    /// <typeparam name="T">
    /// The numeric type of the vector components.
    /// </typeparam>
    /// <remarks>
    /// This type is used for CPU-side calculations such as:
    /// - World-space transformations
    /// - Physics and simulation
    /// - Directional math
    /// - Procedural systems
    ///
    /// This structure is flexible and not restricted to GPU memory layout rules.
    /// </remarks>
    public readonly struct Vec3D<T>
        where T : struct
    {
        /// <summary>
        /// The X component.
        /// </summary>
        public readonly T X;

        /// <summary>
        /// The Y component.
        /// </summary>
        public readonly T Y;

        /// <summary>
        /// The Z component.
        /// </summary>
        public readonly T Z;

        /// <summary>
        /// Initializes a new instance of the <see cref="Vec3D{T}"/> struct.
        /// </summary>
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
    /// <summary>
    /// Represents a generic 4D vector.
    /// </summary>
    /// <typeparam name="T">
    /// The component type of the vector.
    /// </typeparam>
    /// <remarks>
    /// Commonly used for:
    /// - Homogeneous coordinates
    /// - Colors (RGBA)
    /// - Shader data
    /// </remarks>
    public readonly struct Vec4D<T>
        where T : struct
    {
        /// <summary>
        /// The X component.
        /// </summary>
        public readonly T X;

        /// <summary>
        /// The Y component.
        /// </summary>
        public readonly T Y;

        /// <summary>
        /// The Z component.
        /// </summary>
        public readonly T Z;

        /// <summary>
        /// The W component.
        /// </summary>
        public readonly T W;

        /// <summary>
        /// Initializes a new instance of the <see cref="Vec4D{T}"/> struct.
        /// </summary>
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
    /// <summary>
    /// Represents a 4x4 matrix used for 3D transformations.
    /// </summary>
    /// <remarks>
    /// Common use cases:
    /// - Model transformations
    /// - View matrices
    /// - Projection matrices
    /// 
    /// This struct is immutable and optimized for GPU-friendly data layouts.
    /// </remarks>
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

        /// <summary>
        /// Initializes a new instance of the <see cref="Mat4X4"/> struct.
        /// </summary>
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
    /// <summary>
    /// Represents a quaternion used for 3D rotations.
    /// </summary>
    /// <remarks>
    /// Quaternions avoid gimbal lock and provide smooth interpolation
    /// compared to Euler angles.
    /// 
    /// Common use cases:
    /// - Camera rotations
    /// - Object orientation
    /// - Animation blending (SLERP)
    /// </remarks>
    public readonly struct Quaternion
    {
        /// <summary>
        /// The X component.
        /// </summary>
        public readonly float X;

        /// <summary>
        /// The Y component.
        /// </summary>
        public readonly float Y;

        /// <summary>
        /// The Z component.
        /// </summary>
        public readonly float Z;

        /// <summary>
        /// The W component.
        /// </summary>
        public readonly float W;

        /// <summary>
        /// Initializes a new instance of the <see cref="Quaternion"/> struct.
        /// </summary>
        public Quaternion(float x, float y, float z, float w)
        {
            X = x;
            Y = y;
            Z = z;
            W = w;
        }
    }
}
