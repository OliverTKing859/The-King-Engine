using System.Numerics;
using System.Runtime.CompilerServices;

namespace TKingEngine.Mathematics.Albredo.Vector2
{
    /// <summary>
    ///     📋 <b>Generic immutable 2D integer vector struct</b> powering CPU-side discrete mathematics,
    ///     grid coordinates, chunk indexing, tile maps, and integer-based calculations.
    /// </summary>
    /// <typeparam name="T">
    ///     <i>Numeric scalar type constrained to the .NET generic math interface
    ///     <see cref="INumber{TSelf}"/>.</i>
    /// </typeparam>
    /// <remarks>
    ///     <para>
    ///         Provides high-performance immutable vector operations utilizing .NET Generic Math
    ///         for integral and discrete numeric types.
    ///     </para>
    ///     <para>
    ///         Unlike <see cref="Vec2F{T}"/>, this type intentionally omits floating-point specific
    ///         operations such as normalization, interpolation, and length calculations.
    ///     </para>
    ///     <para>
    ///         Implements an immutable design pattern where all algebraic modifications produce
    ///         new result instances.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="Vec2F{T}"/>
    ///         <seealso cref="Vec2"/>
    ///     </para>
    /// </remarks>
    public readonly struct Vec2I<T>
        : IEquatable<Vec2I<T>>
        where T : INumber<T>
    {
        /// <summary>📦 The X Component - Immutable horizontal component value.</summary>
        public readonly T X;
        /// <summary>📦 The Y Component - Immutable vertical component value.</summary>
        public readonly T Y;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="Vec2I{T}"/> struct with specified scalar component values.
        /// </summary>
        /// <param name="x">📦 <i>X - Horizontal scalar component value.</i></param>
        /// <param name="y">📦 <i>Y - Vertical scalar component value.</i></param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec2I(
            T x,
            T y
            )
        {
            X = x;
            Y = y;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // STATIC CONSTANTS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚀 Gets a vector instance with all components set to zero.</summary>
        public static Vec2I<T> Zero
            => new(
                T.Zero,
                T.Zero
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚀 Gets a vector instance with all components set to one.</summary>
        public static Vec2I<T> One
            => new(
                T.One,
                T.One
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🧭 Gets a unit vector pointing along the positive X-axis.</summary>
        public static Vec2I<T> UnitX
            => new(
                T.One,
                T.Zero
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🧭 Gets a unit vector pointing along the positive Y-axis.</summary>
        public static Vec2I<T> UnitY
            => new(
                T.Zero,
                T.One
        );

        // ════════════════════════════════════════════════════════════════════════════════
        // CORE ALGEBRA
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔄 Calculates the component-wise addition of this vector and another instance.</summary>
        /// <param name="other">📦 <i>The second vector operand to add.</i></param>
        /// <returns>🔄 <i>A new vector containing the added component sums.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec2I<T> Add(Vec2I<T> other)
            => new(
                X + other.X,
                Y + other.Y
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔄 Calculates the component-wise subtraction of another vector instance from this vector.</summary>
        /// <param name="other">📦 <i>The second vector operand to subtract.</i></param>
        /// <returns>🔄 <i>A new vector containing the component differences.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec2I<T> Sub(Vec2I<T> other)
            => new(
               X - other.X,
               Y - other.Y
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔄 Scales both vector components uniformly by a scalar factor.</summary>
        /// <param name="scalar">📦 <i>The scalar value to multiply components by.</i></param>
        /// <returns>🔄 <i>A new scaled vector instance.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec2I<T> Scale(T scalar)
            => new(
                X * scalar,
                Y * scalar
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔄 Inverts the sign of both vector components.</summary>
        /// <returns>🔄 <i>A new vector with negated component values.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec2I<T> Negate()
            => new(
                -X,
                -Y
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔄 Converts each component value to its absolute magnitude.</summary>
        /// <returns>🔄 <i>A new vector containing absolute component values.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec2I<T> Abs()
            => new(
                T.Abs(X),
                T.Abs(Y)
        );

        // ════════════════════════════════════════════════════════════════════════════════
        // PRODUCTS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>👋 Calculates the scalar dot product between this vector and another instance.</summary>
        /// <param name="other">📦 <i>The target vector operand.</i></param>
        /// <returns>👋 <i>The resulting scalar dot product.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T Dot(Vec2I<T> other)
            => X * other.X
             + Y * other.Y;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>👋 Calculates the 2D scalar cross product (perpendicular dot product).</summary>
        /// <param name="other">📦 <i>The target vector operand.</i></param>
        /// <returns>👋 <i>The resulting scalar cross product.</i></returns>
        public T Cross(Vec2I<T> other)
            => X * other.Y
            -  Y * other.X;

        // ════════════════════════════════════════════════════════════════════════════════
        // UTILITY
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔄 Restricts each vector component within specified minimum and maximum bounds.</summary>
        /// <param name="min">📦 <i>Lower component bounds.</i></param>
        /// <param name="max">📦 <i>Upper component bounds.</i></param>
        /// <returns>🔄 <i>A new clamped vector instance.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec2I<T> Clamp(
            Vec2I<T> min,
            Vec2I<T> max
            )
            => new(
                T.Clamp(X, min.X, max.X),
                T.Clamp(Y, min.Y, max.Y)
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔄 Determines the component-wise minimum values across two vector instances.</summary>
        /// <param name="a">📦 <i>First vector instance.</i></param>
        /// <param name="b">📦 <i>Second vector instance.</i></param>
        /// <returns>🔄 <i>A vector containing the minimum component values.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec2I<T> Min(
            Vec2I<T> a,
            Vec2I<T> b
            )
            => new(
                T.Min(a.X, b.X),
                T.Min(a.Y, b.Y)
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔄 Determines the component-wise maximum values across two vector instances.</summary>
        /// <param name="a">📦 <i>First vector instance.</i></param>
        /// <param name="b">📦 <i>Second vector instance.</i></param>
        /// <returns>🔄 <i>A vector containing the maximum component values.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec2I<T> Max(
            Vec2I<T> a,
            Vec2I<T> b
            )
            => new(
                T.Max(a.X, b.X),
                T.Max(a.Y, b.Y)
        );

        // ════════════════════════════════════════════════════════════════════════════════
        // OPERATORS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔄 Adds two vector instances component-wise.</summary>
        /// <param name="a">📦 <i>First vector operand.</i></param>
        /// <param name="b">📦 <i>Second vector operand.</i></param>
        /// <returns>🔄 <i>Sum vector result.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec2I<T> operator
            +  (Vec2I<T> a, Vec2I<T> b)
            => a.Add(b);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔄 Subtracts the second vector operand from the first component-wise.</summary>
        /// <param name="a">📦 <i>Minuend vector operand.</i></param>
        /// <param name="b">📦 <i>Subtrahend vector operand.</i></param>
        /// <returns>🔄 <i>Difference vector result.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec2I<T> operator
            -  (Vec2I<T> a, Vec2I<T> b)
            => a.Sub(b);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔄 Negates both components of a vector instance.</summary>
        /// <param name="a">📦 <i>Target vector operand.</i></param>
        /// <returns>🔄 <i>Negated vector result.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec2I<T> operator
            -  (Vec2I<T> a)
            => a.Negate();

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔄 Multiplies vector components by a scalar factor.</summary>
        /// <param name="a">📦 <i>Vector operand.</i></param>
        /// <param name="scalar">📦 <i>Scalar operand.</i></param>
        /// <returns>🔄 <i>Scaled vector result.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec2I<T> operator
            *  (Vec2I<T> a, T scalar)
            => a.Scale(scalar);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔄 Multiplies vector components by a scalar factor.</summary>
        /// <param name="scalar">📦 <i>Scalar operand.</i></param>
        /// <param name="a">📦 <i>Vector operand.</i></param>
        /// <returns>🔄 <i>Scaled vector result.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec2I<T> operator
            *  (T scalar, Vec2I<T> a)
            => a.Scale(scalar);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔄 Divides vector components by a scalar factor.</summary>
        /// <param name="a">📦 <i>Vector dividend.</i></param>
        /// <param name="scalar">📦 <i>Scalar divisor.</i></param>
        /// <returns>🔄 <i>Divided vector result.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec2I<T> operator
            /  (Vec2I<T> a, T scalar)
            => new(
                a.X / scalar,
                a.Y / scalar
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚩 Evaluates component-wise equality between two vector instances.</summary>
        /// <param name="a">📦 <i>First vector to compare.</i></param>
        /// <param name="b">📦 <i>Second vector to compare.</i></param>
        /// <returns>🚩 <i>True if both X and Y components are equal; otherwise false.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator
            == (Vec2I<T> a, Vec2I<T> b)
            => a.Equals(b);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚩 Evaluates component-wise inequality between two vector instances.</summary>
        /// <param name="a">📦 <i>First vector to compare.</i></param>
        /// <param name="b">📦 <i>Second vector to compare.</i></param>
        /// <returns>🚩 <i>True if any component differs; otherwise false.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator
            != (Vec2I<T> a, Vec2I<T> b)
            => !a.Equals(b);

        // ════════════════════════════════════════════════════════════════════════════════
        // EQUALITY / DIAGNOSTICS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚩 Evaluates equality against another vector of the same numeric component type.</summary>
        /// <param name="other">📦 <i>The target vector instance to compare.</i></param>
        /// <returns>🚩 <i>True if both X and Y components are equal; otherwise false.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(Vec2I<T> other)
            => X == other.X
            && Y == other.Y;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public override bool Equals(object? obj)
            => obj is Vec2I<T> other
            && Equals(other);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public override int GetHashCode()
            => HashCode.Combine(X, Y);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public override string ToString()
            => $"({X}, {Y})";
    }
}
