using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace TKingEngine.Abstractions.Core.Mathematics
{
    // ════════════════════════════════════════════════════════════
    // VECTOR 4D (GPU LAYOUT)
    // ════════════════════════════════════════════════════════════
    /// <summary>
    ///     📦 Represents a 4D vector using 32-bit floating-point
    ///     components for GPU memory layouts and vertex data.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         This structure is optimized for graphics APIs and
    ///         follows a sequential memory layout to ensure
    ///         predictable interoperability with native GPU buffers.
    ///     </para>
    ///
    ///     <list type="bullet">
    ///         <item><description>Homogeneous coordinates</description></item>
    ///         <item><description>RGBA color values</description></item>
    ///         <item><description>Shader parameters</description></item>
    ///     </list>
    ///
    ///     <para>
    ///         ⚠️ This type is intended for GPU data transport rather
    ///         than general-purpose mathematical operations. Use
    ///         <see cref="Vec4D{T}"/> for gameplay and physics math.
    ///     </para>
    /// </remarks>
    [StructLayout(LayoutKind.Sequential)]
    public struct Vec4D
    {
        /// <summary>📦 The X component.</summary>
        public float X;

        /// <summary>📦 The Y component.</summary>
        public float Y;

        /// <summary>📦 The Z component.</summary>
        public float Z;

        /// <summary>📦 The W component.</summary>
        public float W;

        // ════════════════════════════════════════════════════════════
        // CONSTRUTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>🚀 Initializes a new instance of the struct.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec4D(
            float x,
            float y,
            float z,
            float w
            )
        {
            X = x;
            Y = y;
            Z = z;
            W = w;
        }

        // ════════════════════════════════════════════════════════════
        /// <summary>🚀 A vector with all components set to zero.</summary>
        public static Vec4D Zero
            => new(
                0f,
                0f,
                0f,
                0f
        );

        // ════════════════════════════════════════════════════════════
        /// <summary>🚀 A vector with all components set to one.</summary>
        public static Vec4D One
            => new(
                1f,
                1f,
                1f,
                1f
        );

        // ════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public override readonly string ToString()
            => $"({X}, {Y}, {Z}, {W})";
    }

    // ════════════════════════════════════════════════════════════
    // VECTOR 3D (GENERIC / CPU MATH)
    // ════════════════════════════════════════════════════════════
    /// <summary>
    ///     📦 Represents a generic immutable 4D vector for
    ///     CPU-side mathematical operations.
    /// </summary>
    /// <typeparam name="T">
    ///     The numeric component type implementing
    ///     <see cref="INumber{TSelf}"/>.
    /// </typeparam>
    /// <remarks>
    ///     <para>
    ///         Unlike <see cref="Vec4D"/>, this type is designed for
    ///         gameplay systems and mathematical calculations rather
    ///         than GPU memory layouts. It has zero dependency on any
    ///         external math library (no Silk.NET, no System.Numerics
    ///         vector types) — only the built-in .NET Generic Math
    ///         interfaces are used.
    ///     </para>
    ///
    ///     <list type="bullet">
    ///         <item><description>Homogeneous coordinates (Transform · Vec4)</description></item>
    ///         <item><description>RGBA color values</description></item>
    ///         <item><description>Shader parameters</description></item>
    ///         <item><description>Quaternion-adjacent math</description></item>
    ///     </list>
    ///
    ///     <para>
    ///         ⚠️ There is intentionally no <c>Cross()</c> here. A
    ///         binary cross product is only well-defined in 3D (and 7D);
    ///         in 4D it would require a second vector operand and a
    ///         different mathematical definition (wedge/exterior
    ///         product), so it is left out to avoid a misleading API.
    ///     </para>
    /// </remarks>
    public readonly struct Vec4D<T> :
        IEquatable<Vec4D<T>>
            where T :
        INumber<T>
    {
        /// <summary>📦 The X component.</summary>
        public readonly T X;

        /// <summary>📦 The Y component.</summary>
        public readonly T Y;

        /// <summary>📦 The Z component.</summary>
        public readonly T Z;

        /// <summary>📦 The W component.</summary>
        public readonly T W;

        // ════════════════════════════════════════════════════════════
        // CONSTRUTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>🚀 Initializes a new instance of the <see cref="Vec4D{T}"/> struct.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec4D(
            T x,
            T y,
            T z,
            T w
            )
        {
            X = x;
            Y = y;
            Z = z;
            W = w;
        }

        /// <summary>
        ///     🔄 Initializes a new instance from a <see cref="Vec3D{T}"/>
        ///     and an explicit <paramref name="w"/> component. Common for
        ///     promoting a 3D point/direction to homogeneous coordinates.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec4D(Vec3D<T> xyz, T w) : this(xyz.X, xyz.Y, xyz.Z, w) { }

        // ════════════════════════════════════════════════════════════
        // STATIC CONSTANTS
        // ════════════════════════════════════════════════════════════
        /// <summary>🚀 A vector with all components set to zero.</summary>
        public static Vec4D<T> Zero
            => new(
                T.Zero,
                T.Zero,
                T.Zero,
                T.Zero
        );

        // ════════════════════════════════════════════════════════════
        /// <summary>🚀 A vector with all components set to one.</summary>
        public static Vec4D<T> One
            => new(
                T.One,
                T.One,
                T.One,
                T.One
        );

        // ════════════════════════════════════════════════════════════
        /// <summary>🧭 Unit vector pointing along the X-axis.</summary>
        public static Vec4D<T> UnitX
            => new(
                T.One,
                T.Zero,
                T.Zero,
                T.Zero
        );

        // ════════════════════════════════════════════════════════════
        /// <summary>🧭 Unit vector pointing along the Y-axis.</summary>
        public static Vec4D<T> UnitY
            => new(
                T.Zero,
                T.One,
                T.Zero,
                T.Zero
        );

        // ════════════════════════════════════════════════════════════
        /// <summary>🧭 Unit vector pointing along the Z-axis.</summary>
        public static Vec4D<T> UnitZ
            => new(
                T.Zero,
                T.Zero,
                T.One,
                T.Zero
        );

        // ════════════════════════════════════════════════════════════
        /// <summary>🧭 Unit vector pointing along the W-axis.</summary>
        public static Vec4D<T> UnitW
            => new(
                T.Zero,
                T.Zero,
                T.Zero,
                T.One
        );

        // ════════════════════════════════════════════════════════════
        // SWIZZLING
        // ════════════════════════════════════════════════════════════
        /// <summary>🧭 Returns the X, Y and Z components as a <see cref="Vec3D{T}"/>, dropping W.</summary>
        public Vec3D<T> Xyz
            => new(
                X,
                Y,
                Z
        );

        // ════════════════════════════════════════════════════════════
        // CORE ALGEBRA (IMMUTABLE STYLE)
        // ════════════════════════════════════════════════════════════
        /// <summary>🔄 Returns a new vector with added values.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec4D<T> Add(
            Vec4D<T> other
            )
            => new(
                X + other.X,
                Y + other.Y,
                Z + other.Z,
                W + other.W
        );

        // ════════════════════════════════════════════════════════════
        /// <summary>🔄 Returns a new vector with subtracted values.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec4D<T> Sub(
            Vec4D<T> other
            )
            => new(
                X - other.X,
                Y - other.Y,
                Z - other.Z,
                W - other.W
        );

        // ════════════════════════════════════════════════════════════
        /// <summary>🔄 Returns a scaled vector.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec4D<T> Scale(
            T scalar
            )
            => new(
                X * scalar,
                Y * scalar,
                Z * scalar,
                W * scalar
        );

        // ════════════════════════════════════════════════════════════
        /// <summary>🔄 Returns a component-wise negated vector.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec4D<T> Negate()
            => new(
                -X,
                -Y,
                -Z,
                -W
        );

        // ════════════════════════════════════════════════════════════
        /// <summary>🔄 Returns a component-wise absolute vector.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec4D<T> Abs()
            => new(
                T.Abs(X),
                T.Abs(Y),
                T.Abs(Z),
                T.Abs(W)
        );

        // ════════════════════════════════════════════════════════════
        // PRODUCTS
        // ════════════════════════════════════════════════════════════
        /// <summary>🔍 Computes the dot product with another vector.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T Dot(
            Vec4D<T> other
            )
            => X * other.X
             + Y * other.Y
             + Z * other.Z
             + W * other.W;

        // ════════════════════════════════════════════════════════════
        // LENGTH / NORMALIZATION
        // ════════════════════════════════════════════════════════════
        /// <summary>🚀 Returns the squared length of the vector (cheap, avoids sqrt).</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T LengthSquared()
            => X * X
             + Y * Y
             + Z * Z
             + W * W;

        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚀 Returns the length (magnitude) of the vector.
        /// </summary>
        /// <remarks>
        ///     ⚠️ Internally promotes to <see cref="double"/> to compute
        ///     the square root, then converts back to <typeparamref name="T"/>.
        ///     This keeps the type fully generic without requiring an
        ///     <c>IRootFunctions&lt;T&gt;</c> constraint.
        /// </remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T Length()
        {
            double lengthSquared = double.
                CreateChecked(LengthSquared()
            );

            return T.CreateChecked(
                System.Math.Sqrt(lengthSquared)
            );
        }

        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚀 Returns a unit-length vector pointing in the same
        ///     direction. Returns <see cref="Zero"/> if the vector's
        ///     length is zero, to avoid division-by-zero.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec4D<T> Normalize()
        {
            T length = Length();
            return length == T.Zero ? Zero :
                new Vec4D<T>(
                    X / length,
                    Y / length,
                    Z / length,
                    W / length
            );
        }

        // ════════════════════════════════════════════════════════════
        // DISTANCE
        // ════════════════════════════════════════════════════════════
        /// <summary>🔍 Computes the distance to another vector.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T Distance(Vec4D<T> other)
            => Sub(other).Length();

        // ════════════════════════════════════════════════════════════
        /// <summary>🔍 Computes the squared distance to another vector (cheap, avoids sqrt).</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T DistanceSquared(Vec4D<T> other)
            => Sub(other).LengthSquared();

        // ════════════════════════════════════════════════════════════
        // INTERPOLATION / UTILITY
        // ════════════════════════════════════════════════════════════
        /// <summary>🔄 Linearly interpolates between two vectors by <paramref name="t"/> (0..1).</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec4D<T> Lerp(
            Vec4D<T> a,
            Vec4D<T> b,
            T t
            )
            => new(
                a.X + (b.X - a.X) * t,
                a.Y + (b.Y - a.Y) * t,
                a.Z + (b.Z - a.Z) * t,
                a.W + (b.W - a.W) * t
        );

        // ════════════════════════════════════════════════════════════
        /// <summary>🔄 Reflects this vector off a surface with the given normal.</summary>
        /// <remarks>⚠️ <paramref name="normal"/> is expected to already be normalized.</remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec4D<T> Reflect(
            Vec4D<T> normal
            )
        {
            T two = T.One + T.One;
            T dot = Dot(normal);

            return Sub(
                normal.Scale(two * dot)
            );
        }

        // ════════════════════════════════════════════════════════════
        /// <summary>🔄 Clamps each component between the corresponding components of <paramref name="min"/> and <paramref name="max"/>.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec4D<T> Clamp(
            Vec4D<T> min,
            Vec4D<T> max
            )
            => new(
                T.Clamp(X, min.X, max.X),
                T.Clamp(Y, min.Y, max.Y),
                T.Clamp(Z, min.Z, max.Z),
                T.Clamp(W, min.W, max.W)
        );

        // ════════════════════════════════════════════════════════════
        /// <summary>🔄 Returns a vector with the component-wise minimum of two vectors.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec4D<T> Min(
            Vec4D<T> a,
            Vec4D<T> b
            )
            => new(
                T.Min(a.X, b.X),
                T.Min(a.Y, b.Y),
                T.Min(a.Z, b.Z),
                T.Min(a.W, b.W)
        );

        // ════════════════════════════════════════════════════════════
        /// <summary>🔄 Returns a vector with the component-wise maximum of two vectors.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec4D<T> Max(
            Vec4D<T> a,
            Vec4D<T> b
            )
            => new(
                T.Max(a.X, b.X),
                T.Max(a.Y, b.Y),
                T.Max(a.Z, b.Z),
                T.Max(a.W, b.W)
        );

        // ════════════════════════════════════════════════════════════
        // OPERATORS
        // ════════════════════════════════════════════════════════════
        /// <summary>🔄 Adds two vectors component-wise.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec4D<T> operator +(
            Vec4D<T> a,
            Vec4D<T> b
            )
            => a.Add(b);

        // ════════════════════════════════════════════════════════════
        /// <summary>🔄 Subtracts two vectors component-wise.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec4D<T> operator -(
            Vec4D<T> a,
            Vec4D<T> b
            )
            => a.Sub(b);

        // ════════════════════════════════════════════════════════════
        /// <summary>🔄 Negates a vector.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec4D<T> operator -(
            Vec4D<T> a
            )
            => a.Negate();

        // ════════════════════════════════════════════════════════════
        /// <summary>🔄 Multiplies a vector by a scalar.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec4D<T> operator *(
            Vec4D<T> a,
            T scalar
            )
            => a.Scale(scalar);

        // ════════════════════════════════════════════════════════════
        /// <summary>🔄 Multiplies a vector by a scalar.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec4D<T> operator *(
            T scalar,
            Vec4D<T> a
            )
            => a.Scale(scalar);

        // ════════════════════════════════════════════════════════════
        /// <summary>🔄 Divides a vector by a scalar.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec4D<T> operator /(
            Vec4D<T> a,
            T scalar
            )
            => new(
                a.X / scalar,
                a.Y / scalar,
                a.Z / scalar,
                a.W / scalar
        );

        // ════════════════════════════════════════════════════════════
        /// <summary>✅ Determines whether two vectors are equal.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator ==(
            Vec4D<T> a,
            Vec4D<T> b
            )
            => a.Equals(b);

        // ════════════════════════════════════════════════════════════
        /// <summary>✅ Determines whether two vectors are not equal.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator !=(
            Vec4D<T> a,
            Vec4D<T> b
            )
            => !a.Equals(b);

        // ════════════════════════════════════════════════════════════
        // EQUALITY / DIAGNOSTICS
        // ════════════════════════════════════════════════════════════
        /// <summary>✅ Determines whether this vector equals another.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(
            Vec4D<T> other
            )
            => X == other.X
            && Y == other.Y
            && Z == other.Z
            && W == other.W;

        // ════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public override bool Equals(
            object? obj
            )
            => obj is Vec4D<T> other
            && Equals(other);

        // ════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public override int GetHashCode()
            => HashCode.Combine(
                X,
                Y,
                Z,
                W
        );

        // ════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public override string ToString()
            => $"({X}, {Y}, {Z}, {W})";
    }
}
