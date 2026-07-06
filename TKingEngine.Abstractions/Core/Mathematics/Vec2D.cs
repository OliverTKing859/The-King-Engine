using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace TKingEngine.Abstractions.Core.Mathematics
{
    // ════════════════════════════════════════════════════════════
    // VECTOR 2D (GPU LAYOUT)
    // ════════════════════════════════════════════════════════════
    /// <summary>
    ///     📦 Represents a 2D vector using 32-bit floating-point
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
    ///         <item><description>Vertex positions</description></item>
    ///         <item><description>Texture coordinates (UVs)</description></item>
    ///         <item><description>Screen-space coordinates</description></item>
    ///     </list>
    ///
    ///     <para>
    ///         ⚠️ This type is intended for GPU data transport rather
    ///         than general-purpose mathematical operations. Use
    ///         <see cref="Vec2D{T}"/> for gameplay and physics math.
    ///     </para>
    /// </remarks>
    [StructLayout(LayoutKind.Sequential)]
    public struct Vec2D
    {
        /// <summary>📦 The X component.</summary>
        public float X;

        /// <summary>📦 The Y component.</summary>
        public float Y;

        // ════════════════════════════════════════════════════════════
        // CONSTRUTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>🚀 Initializes a new instance of the struct.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec2D(
            float x,
            float y
            )
        {
            X = x;
            Y = y;
        }

        // ════════════════════════════════════════════════════════════
        /// <summary>🚀 A vector with all components set to zero.</summary>
        public static Vec2D Zero
            => new(
                0f,
                0f
        );

        // ════════════════════════════════════════════════════════════
        /// <summary>🚀 A vector with all components set to one.</summary>
        public static Vec2D One
            => new(
                1f,
                1f
        );

        // ════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public override readonly string ToString()
            => $"({X}, {Y})";
    }

    // ════════════════════════════════════════════════════════════
    // VECTOR 2D (GENERIC / CPU MATH)
    // ════════════════════════════════════════════════════════════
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
    ///         than GPU memory layouts. It has zero dependency on any
    ///         external math library (no Silk.NET, no System.Numerics
    ///         vector types) — only the built-in .NET Generic Math
    ///         interfaces are used.
    ///     </para>
    ///
    ///     <list type="bullet">
    ///         <item><description>Physics simulation</description></item>
    ///         <item><description>Gameplay logic</description></item>
    ///         <item><description>Procedural generation</description></item>
    ///         <item><description>General vector mathematics</description></item>
    ///     </list>
    /// </remarks>
    public readonly struct Vec2D<T> :
        IEquatable<Vec2D<T>>
            where T :
        INumber<T>
    {
        /// <summary>📦 The X component.</summary>
        public readonly T X;

        /// <summary>📦 The Y component.</summary>
        public readonly T Y;

        // ════════════════════════════════════════════════════════════
        // CONSTRUTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>🚀 Initializes a new instance of the <see cref="Vec2D{T}"/> struct.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec2D(
            T x,
            T y
            )
        {
            X = x;
            Y = y;
        }

        // ════════════════════════════════════════════════════════════
        // STATIC CONSTANTS
        // ════════════════════════════════════════════════════════════
        /// <summary>🚀 A vector with all components set to zero.</summary>
        public static Vec2D<T> Zero
            => new(
                T.Zero,
                T.Zero
        );

        // ════════════════════════════════════════════════════════════
        /// <summary>🚀 A vector with all components set to one.</summary>
        public static Vec2D<T> One
            => new(
                T.One,
                T.One
        );

        // ════════════════════════════════════════════════════════════
        /// <summary>🧭 Unit vector pointing along the X-axis.</summary>
        public static Vec2D<T> UnitX
            => new(
                T.One,
                T.Zero
        );

        // ════════════════════════════════════════════════════════════
        /// <summary>🧭 Unit vector pointing along the Y-axis.</summary>
        public static Vec2D<T> UnitY
            => new(
                T.Zero,
                T.One
        );

        // ════════════════════════════════════════════════════════════
        // CORE ALGEBRA (IMMUTABLE STYLE)
        // ════════════════════════════════════════════════════════════
        /// <summary>🔄 Returns a new vector with added values.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec2D<T> Add(
            Vec2D<T> other
            )
            => new(
                X + other.X,
                Y + other.Y
        );

        // ════════════════════════════════════════════════════════════
        /// <summary>🔄 Returns a new vector with subtracted values.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec2D<T> Sub(
            Vec2D<T> other
            )
            => new(
                X - other.X,
                Y - other.Y
        );

        // ════════════════════════════════════════════════════════════
        /// <summary>🔄 Returns a scaled vector.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec2D<T> Scale(
            T scalar
            )
            => new(
                X * scalar,
                Y * scalar
        );

        // ════════════════════════════════════════════════════════════
        /// <summary>🔄 Returns a component-wise negated vector.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec2D<T> Negate()
            => new(
                -X,
                -Y
        );

        // ════════════════════════════════════════════════════════════
        /// <summary>🔄 Returns a component-wise absolute vector.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec2D<T> Abs()
            => new(
                T.Abs(X),
                T.Abs(Y)
        );

        // ════════════════════════════════════════════════════════════
        // PRODUCTS
        // ════════════════════════════════════════════════════════════
        /// <summary>🔍 Computes the dot product with another vector.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T Dot(
            Vec2D<T> other
            )
            => X * other.X
             + Y * other.Y;

        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔍 Computes the 2D "perpendicular dot product" (scalar cross
        ///     product). Positive if <paramref name="other"/> lies
        ///     counter-clockwise from this vector.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T Cross(
            Vec2D<T> other
            )
            => X * other.Y
            -  Y * other.X;

        // ════════════════════════════════════════════════════════════
        // LENGTH / NORMALIZATION
        // ════════════════════════════════════════════════════════════
        /// <summary>🚀 Returns the squared length of the vector (cheap, avoids sqrt).</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T LengthSquared()
            => X * X
            +  Y * Y;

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
            double lengthSquared =
                double.CreateChecked(
                    LengthSquared()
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
        public Vec2D<T> Normalize()
        {
            T length = Length();
            return length == T.Zero ? Zero :
                new Vec2D<T>(
                    X / length,
                    Y / length
            );
        }

        // ════════════════════════════════════════════════════════════
        // DISTANCE
        // ════════════════════════════════════════════════════════════
        /// <summary>🔍 Computes the distance to another vector.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T Distance(
            Vec2D<T> other
            )
            => Sub(other).Length();

        // ════════════════════════════════════════════════════════════
        /// <summary>🔍 Computes the squared distance to another vector (cheap, avoids sqrt).</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T DistanceSquared(
            Vec2D<T> other
            )
            => Sub(other).LengthSquared();

        // ════════════════════════════════════════════════════════════
        // INTERPOLATION / UTILITY
        // ════════════════════════════════════════════════════════════
        /// <summary>🔄 Linearly interpolates between two vectors by <paramref name="t"/> (0..1).</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec2D<T> Lerp(
            Vec2D<T> a,
            Vec2D<T> b,
            T t
            )
            => new(
                a.X + (b.X - a.X) * t,
                a.Y + (b.Y - a.Y) * t
        );

        // ════════════════════════════════════════════════════════════
        /// <summary>🔄 Reflects this vector off a surface with the given normal.</summary>
        /// <remarks>⚠️ <paramref name="normal"/> is expected to already be normalized.</remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec2D<T> Reflect(
            Vec2D<T> normal
            )
        {
            T two = T.One + T.One;
            T dot = Dot(normal);

            return Sub(normal
                .Scale(two * dot)
            );
        }

        // ════════════════════════════════════════════════════════════
        /// <summary>🔄 Clamps each component between the corresponding components of <paramref name="min"/> and <paramref name="max"/>.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec2D<T> Clamp(
            Vec2D<T> min,
            Vec2D<T> max
            )
            => new(
                T.Clamp(X, min.X, max.X),
                T.Clamp(Y, min.Y, max.Y)
        );

        // ════════════════════════════════════════════════════════════
        /// <summary>🔄 Returns a vector with the component-wise minimum of two vectors.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec2D<T> Min(
            Vec2D<T> a,
            Vec2D<T> b
            )
            => new(
                T.Min(a.X, b.X),
                T.Min(a.Y, b.Y)
        );

        // ════════════════════════════════════════════════════════════
        /// <summary>🔄 Returns a vector with the component-wise maximum of two vectors.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec2D<T> Max(
            Vec2D<T> a,
            Vec2D<T> b
            )
            => new(
                T.Max(a.X, b.X),
                T.Max(a.Y, b.Y)
        );

        // ════════════════════════════════════════════════════════════
        // OPERATORS
        // ════════════════════════════════════════════════════════════
        /// <summary>🔄 Adds two vectors component-wise.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec2D<T> operator +(
            Vec2D<T> a,
            Vec2D<T> b
            )
            => a.Add(b);

        // ════════════════════════════════════════════════════════════
        /// <summary>🔄 Subtracts two vectors component-wise.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec2D<T> operator -(
            Vec2D<T> a,
            Vec2D<T> b
            )
            => a.Sub(b);

        // ════════════════════════════════════════════════════════════
        /// <summary>🔄 Negates a vector.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec2D<T> operator -(
            Vec2D<T> a
            )
            => a.Negate();

        // ════════════════════════════════════════════════════════════
        /// <summary>🔄 Multiplies a vector by a scalar.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec2D<T> operator *(
            Vec2D<T> a,
            T scalar
            )
            => a.Scale(scalar);

        // ════════════════════════════════════════════════════════════
        /// <summary>🔄 Multiplies a vector by a scalar.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec2D<T> operator *(
            T scalar,
            Vec2D<T> a
            )
            => a.Scale(scalar);

        // ════════════════════════════════════════════════════════════
        /// <summary>🔄 Divides a vector by a scalar.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec2D<T> operator /(
            Vec2D<T> a,
            T scalar
            )
            => new(
                a.X / scalar,
                a.Y / scalar
        );

        // ════════════════════════════════════════════════════════════
        /// <summary>✅ Determines whether two vectors are equal.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator ==(
            Vec2D<T> a,
            Vec2D<T> b
            )
            => a.Equals(b);

        // ════════════════════════════════════════════════════════════
        /// <summary>✅ Determines whether two vectors are not equal.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator !=(
            Vec2D<T> a,
            Vec2D<T> b
            )
            => !a.Equals(b);

        // ════════════════════════════════════════════════════════════
        // EQUALITY / DIAGNOSTICS
        // ════════════════════════════════════════════════════════════
        /// <summary>✅ Determines whether this vector equals another.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(
            Vec2D<T> other
            )
            => X == other.X
            && Y == other.Y;

        // ════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public override bool Equals(
            object? obj
            )
            => obj is Vec2D<T> other
            && Equals(other);

        // ════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public override int GetHashCode()
            => HashCode.Combine(
                X,
                Y
        );

        // ════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public override string ToString()
            => $"({X}, {Y})";
    }
}
