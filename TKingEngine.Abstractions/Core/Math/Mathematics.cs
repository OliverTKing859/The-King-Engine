using System.Numerics;
using System.Runtime.InteropServices;

namespace TKingEngine.Abstractions.Core.Math
{
    // ════════════════════════════════════════════════════════════
    // VECTOR 2D
    // ════════════════════════════════════════════════════════════
    /// <summary>
    ///     📦 Represents a 2D vector using 32-bit floating-point
    ///     components for GPU memory layouts and vertex data.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         This structure is optimized for graphics APIs such as
    ///         Vulkan and follows a sequential memory layout to ensure
    ///         predictable interoperability with native GPU buffers.
    ///     </para>
    ///
    ///     <list type="bullet">
    ///         <item>
    ///             <description>Vertex positions</description>
    ///         </item>
    ///         <item>
    ///             <description>Texture coordinates (UVs)</description>
    ///         </item>
    ///         <item>
    ///             <description>Screen-space coordinates</description>
    ///         </item>
    ///     </list>
    ///
    ///     <para>
    ///         ⚠️ This type is intended for GPU data transport rather
    ///         than general-purpose mathematical operations.
    ///     </para>
    /// </remarks>
    [StructLayout(LayoutKind.Sequential)]
    public struct Vec2D
    {
        /// <summary>📦 The X component.</summary>
        public float X;

        /// <summary>📦 The Y component.</summary>
        public float Y;

        /// <summary>🚀 Initializes a new instance of the struct.</summary>
        public Vec2D(float x, float y)
        {
            X = x;
            Y = y;
        }

        public static Vec2D Zero => new(0, 0);
    }

    // ════════════════════════════════════════════════════════════s
    /// <summary>
    ///     📦 Represents a generic immutable 2D vector for
    ///     CPU-side mathematical operations.
    /// </summary>
    /// <typeparam name="T">
    ///     The numeric component type implementing
    ///     <see cref="INumber{TSelf}"/>.
    /// </typeparam>
    /// <remarks>
    ///     <para>
    ///         Unlike <see cref="Vec2D"/>, this type is designed for
    ///         gameplay systems and mathematical calculations rather
    ///         than GPU memory layouts.
    ///     </para>
    ///
    ///     <list type="bullet">
    ///         <item>
    ///             <description>Physics simulation</description>
    ///         </item>
    ///         <item>
    ///             <description>Gameplay logic</description>
    ///         </item>
    ///         <item>
    ///             <description>Procedural generation</description>
    ///         </item>
    ///         <item>
    ///             <description>General vector mathematics</description>
    ///         </item>
    ///     </list>
    /// </remarks>
    public readonly struct Vec2D<T>
        where T : INumber<T>
    {
        /// <summary>📦 The X component.</summary>
        public readonly T X;

        /// <summary>📦 The Y component.</summary>
        public readonly T Y;

        /// <summary>🚀 Initializes a new instance of the <see cref="Vec2D{T}"/> struct.</summary>
        public Vec2D(T x, T y)
        {
            X = x;
            Y = y;
        }

        // ════════════════════════════════════════════════════════════
        // STATIC CONSTANTS
        // ════════════════════════════════════════════════════════════
        /// <summary>🚀 Represents a vector with all components set to zero.</summary>
        public static Vec2D<T> Zero => new(T.Zero, T.Zero);

        /// <summary>🚀 Represents a vector with all components set to one.</summary>
        public static Vec2D<T> One => new(T.One, T.One);

        /// <summary>🧭 Unit vector pointing along the X-axis.</summary>
        public static Vec2D<T> UnitX => new(T.One, T.Zero);

        /// <summary>🧭 Unit vector pointing along the Y-axis.</summary>
        public static Vec2D<T> UnitY => new(T.Zero, T.One);

        // ════════════════════════════════════════════════════════════
        // CORE OPERATIONS (IMMUTABLE STYLE)
        // ════════════════════════════════════════════════════════════
        /// <summary>🔄 Returns a new vector with added values.</summary>
        public Vec2D<T> Add(Vec2D<T> other)
            => new(X + other.X, Y + other.Y);

        /// <summary>🔄 Returns a new vector with subtracted values.</summary>
        public Vec2D<T> Sub(Vec2D<T> other)
            => new(X - other.X, Y - other.Y);

        /// <summary>🔄 Returns a scaled vector.</summary>
        public Vec2D<T> Scale(T scalar)
            => new(X * scalar, Y * scalar);

        /// <summary>🔄 Adds two vectors component-wise.</summary>
        public static Vec2D<T> operator +(Vec2D<T> a, Vec2D<T> b)
            => new(a.X + b.X, a.Y + b.Y);

        /// <summary>🔄 Subtracts two vectors component-wise.</summary>
        public static Vec2D<T> operator -(Vec2D<T> a, Vec2D<T> b)
            => new(a.X - b.X, a.Y - b.Y);

        /// <summary>🔄 Multiplies a vector by a scalar.</summary>
        public static Vec2D<T> operator *(Vec2D<T> a, T scalar)
            => new(a.X * scalar, a.Y * scalar);
    }

    // ════════════════════════════════════════════════════════════
    // VECTOR 3D
    // ════════════════════════════════════════════════════════════
    /// <summary>
    ///     📦 Represents a 3D vector using 32-bit floating-point
    ///     components for GPU memory layouts.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         This structure is commonly used for rendering-related
    ///         vertex attributes and remains compatible with native
    ///         graphics APIs.
    ///     </para>
    ///
    ///     <list type="bullet">
    ///         <item>
    ///             <description>World positions</description>
    ///         </item>
    ///         <item>
    ///             <description>Vertex colors</description>
    ///         </item>
    ///         <item>
    ///             <description>Surface normals</description>
    ///         </item>
    ///         <item>
    ///             <description>Direction vectors</description>
    ///         </item>
    ///     </list>
    /// </remarks>
    public struct Vec3D
    {
        /// <summary>📦 The X component.</summary>
        public float X;

        /// <summary>📦 The Y component.</summary>
        public float Y;

        /// <summary>📦 The Z component.</summary>
        public float Z;

        public Vec3D(float x, float y, float z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public static Vec3D Zero => new(0, 0, 0);
    }

    // ════════════════════════════════════════════════════════════
    /// <summary>
    ///     📦 Represents a generic immutable 3D vector for
    ///     CPU-side numerical computations.
    /// </summary>
    /// <typeparam name="T">
    ///     The component type of the vector.
    /// </typeparam>
    /// <remarks>
    ///     <para>
    ///         This type provides a flexible representation for
    ///         mathematical calculations without imposing GPU memory
    ///         layout requirements.
    ///     </para>
    ///
    ///     <list type="bullet">
    ///         <item>
    ///             <description>World-space calculations</description>
    ///         </item>
    ///         <item>
    ///             <description>Physics simulation</description>
    ///         </item>
    ///         <item>
    ///             <description>Transform computations</description>
    ///         </item>
    ///         <item>
    ///             <description>Procedural algorithms</description>
    ///         </item>
    ///     </list>
    /// </remarks>
    public readonly struct Vec3D<T>
        where T : struct
    {
        /// <summary>📦 The X component.</summary>
        public readonly T X;

        /// <summary>📦 The Y component.</summary>
        public readonly T Y;

        /// <summary>📦 The Z component.</summary>
        public readonly T Z;

        /// <summary>🚀 Initializes a new instance of the <see cref="Vec3D{T}"/> struct.</summary>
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
    ///     📦 Represents a generic immutable 4D vector.
    /// </summary>
    /// <typeparam name="T">
    ///     The component type of the vector.
    /// </typeparam>
    /// <remarks>
    ///     <para>
    ///         Four-dimensional vectors are commonly used by rendering
    ///         systems and mathematical transformations.
    ///     </para>
    ///
    ///     <list type="bullet">
    ///         <item>
    ///             <description>Homogeneous coordinates</description>
    ///         </item>
    ///         <item>
    ///             <description>RGBA color values</description>
    ///         </item>
    ///         <item>
    ///             <description>Shader parameters</description>
    ///         </item>
    ///         <item>
    ///             <description>Matrix operations</description>
    ///         </item>
    ///     </list>
    /// </remarks>
    public readonly struct Vec4D<T>
        where T : struct
    {
        /// <summary>📦 The X component.</summary>
        public readonly T X;

        /// <summary>📦 The Y component.</summary>
        public readonly T Y;

        /// <summary>📦 The Z component.</summary>
        public readonly T Z;

        /// <summary>📦 The W component.</summary>
        public readonly T W;

        /// <summary>🚀 Initializes a new instance of the <see cref="Vec4D{T}"/> struct.</summary>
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
    ///     📦 Represents an immutable 4×4 matrix used for
    ///     three-dimensional transformations.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         This matrix is primarily intended for graphics pipelines
    ///         and transformation calculations.
    ///     </para>
    ///
    ///     <list type="bullet">
    ///         <item>
    ///             <description>Model transformations</description>
    ///         </item>
    ///         <item>
    ///             <description>View transformations</description>
    ///         </item>
    ///         <item>
    ///             <description>Projection matrices</description>
    ///         </item>
    ///     </list>
    ///
    ///     <para>
    ///         The immutable design allows safe sharing across systems
    ///         while remaining suitable for GPU-friendly memory layouts.
    ///     </para>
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

        /// <summary>🚀 Initializes a new instance of the <see cref="Mat4X4"/> struct.</summary>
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
    ///     📦 Represents a quaternion used for three-dimensional
    ///     rotations and orientations.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Quaternions provide stable rotational mathematics and
    ///         avoid gimbal lock, making them the preferred choice for
    ///         animation and camera systems.
    ///     </para>
    ///
    ///     <list type="bullet">
    ///         <item>
    ///             <description>Object orientation</description>
    ///         </item>
    ///         <item>
    ///             <description>Camera rotation</description>
    ///         </item>
    ///         <item>
    ///             <description>Smooth interpolation (SLERP)</description>
    ///         </item>
    ///         <item>
    ///             <description>Animation blending</description>
    ///         </item>
    ///     </list>
    /// </remarks>
    public readonly struct Quaternion
    {
        /// <summary>📦 The X component.</summary>
        public readonly float X;

        /// <summary>📦 The Y component.</summary>
        public readonly float Y;

        /// <summary>📦 The Z component.</summary>
        public readonly float Z;

        /// <summary>📦 The W component.</summary>
        public readonly float W;

        /// <summary>🚀 Initializes a new instance of the <see cref="Quaternion"/> struct.</summary>
        public Quaternion(float x, float y, float z, float w)
        {
            X = x;
            Y = y;
            Z = z;
            W = w;
        }
    }
}
