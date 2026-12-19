using System.Numerics;
using System.Runtime.CompilerServices;

namespace TKingEngine.Mathematics.Albredo.Vector3
{
    // ════════════════════════════════════════════════════════════════════════════════
    // VECTOR 3D (GENERIC / CPU MATH)
    // ════════════════════════════════════════════════════════════════════════════════
    /// <summary>
    ///     📋 <b>Generic immutable 3D vector struct</b> powering CPU-side mathematics, gameplay calculations, world-space operations, and physics simulations.
    /// </summary>
    /// <typeparam name="T"><i>Numeric scalar type constrained to .NET generic math interface <see cref="INumber{TSelf}"/>.</i></typeparam>
    /// <remarks>
    ///     <para>
    ///         Provides high-performance 3D vector operations utilizing .NET Generic Math, operating independently of external graphics or vendor libraries.
    ///     </para>
    ///     <para>
    ///         Implements an immutable design pattern where all algebraic modifications produce new result instances.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="Vec3"/>
    ///         <seealso cref="Vec3F{T}"/>
    ///     </para>
    /// </remarks>
    public readonly struct Vec3I<T> :
        IEquatable<Vec3I<T>> where T :
        INumber<T>
    {
        /// <summary>📦 The X Component - Immutable horizontal component value.</summary>
        public readonly T X;
        /// <summary>📦 The Y Component - Immutable vertical component value.</summary>
        public readonly T Y;
        /// <summary>📦 The Z Component - Immutable depth component value.</summary>
        public readonly T Z;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="Vec3I{T}"/> struct with specified scalar component values.
        /// </summary>
        /// <param name="x">📦 <i>Horizontal scalar component value.</i></param>
        /// <param name="y">📦 <i>Vertical scalar component value.</i></param>
        /// <param name="z">📦 <i>Depth scalar component value.</i></param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec3I(
            T x,
            T y,
            T z
            )
        {
            X = x;
            Y = y;
            Z = z;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // STATIC CONSTANTS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚀 Gets a vector instance with all components set to zero.</summary>
        public static Vec3I<T> Zero
            => new(
                T.Zero,
                T.Zero,
                T.Zero
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚀 Gets a vector instance with all components set to one.</summary>
        public static Vec3I<T> One
            => new(
                T.One,
                T.One,
                T.One
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🧭 Gets a unit vector pointing along the positive X-axis.</summary>
        public static Vec3I<T> UnitX
            => new(
                T.One,
                T.Zero,
                T.Zero
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🧭 Gets a unit vector pointing along the positive Y-axis.</summary>
        public static Vec3I<T> UnitY
            => new(
                T.Zero,
                T.One,
                T.Zero
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🧭 Gets a unit vector pointing along the positive Z-axis.</summary>
        public static Vec3I<T> UnitZ
            => new(
                T.Zero,
                T.Zero,
                T.One
        );

        // ════════════════════════════════════════════════════════════════════════════════
        // CORE ALGEBRA (IMMUTABLE STYLE)
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔄 Calculates the component-wise addition of this vector and another instance.</summary>
        /// <param name="other">📦 <i>The second vector operand to add.</i></param>
        /// <returns>🔄 <i>A new vector containing the added component sums.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec3I<T> Add(Vec3I<T> other)
            => new(
                X + other.X,
                Y + other.Y,
                Z + other.Z
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔄 Calculates the component-wise subtraction of another vector instance from this vector.</summary>
        /// <param name="other">📦 <i>The second vector operand to subtract.</i></param>
        /// <returns>🔄 <i>A new vector containing the component differences.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec3I<T> Sub(Vec3I<T> other)
            => new(
                X - other.X,
                Y - other.Y,
                Z - other.Z
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔄 Scales all three vector components uniformly by a scalar factor.</summary>
        /// <param name="scalar">📦 <i>The scalar value to multiply components by.</i></param>
        /// <returns>🔄 <i>A new vector scaled by the provided scalar value.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec3I<T> Scale(T scalar)
            => new(
                X * scalar,
                Y * scalar,
                Z * scalar
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔄 Inverts the sign of all vector components.</summary>
        /// <returns>🔄 <i>A new vector with component-wise negated values.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec3I<T> Negate()
            => new(
                -X,
                -Y,
                -Z
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔄 Converts each component value to its absolute magnitude.</summary>
        /// <returns>🔄 <i>A new vector containing absolute component values.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec3I<T> Abs()
            => new(
                T.Abs(X),
                T.Abs(Y),
                T.Abs(Z)
        );

        // ════════════════════════════════════════════════════════════════════════════════
        // PRODUCTS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>👋 Calculates the scalar dot product between this vector and another instance.</summary>
        /// <param name="other">📦 <i>The target vector operand for dot product calculation.</i></param>
        /// <returns>👋 <i>The resulting scalar dot product value.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T Dot(Vec3I<T> other)
            => X * other.X
             + Y * other.Y
             + Z * other.Z;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>👋 Calculates the 3D vector cross product against another instance, producing a vector orthogonal to both operands.</summary>
        /// <param name="other">📦 <i>The target vector operand for cross product calculation.</i></param>
        /// <returns>👋 <i>A new vector representing the perpendicular cross product direction.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec3I<T> Cross(Vec3I<T> other)
            => new(
                Y * other.Z - Z * other.Y,
                Z * other.X - X * other.Z,
                X * other.Y - Y * other.X
        );

        // ════════════════════════════════════════════════════════════════════════════════
        // UTILITY
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔄 Restricts each vector component within specified minimum and maximum boundary vectors.</summary>
        /// <param name="min">📦 <i>Lower component bounds.</i></param>
        /// <param name="max">📦 <i>Upper component bounds.</i></param>
        /// <returns>🔄 <i>A new clamped vector instance.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec3I<T> Clamp(
            Vec3I<T> min,
            Vec3I<T> max
            )
            => new(
                T.Clamp(X, min.X, max.X),
                T.Clamp(Y, min.Y, max.Y),
                T.Clamp(Z, min.Z, max.Z)
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔄 Determines component-wise minimum values across two vector instances.</summary>
        /// <param name="a">📦 <i>First vector instance to evaluate.</i></param>
        /// <param name="b">📦 <i>Second vector instance to evaluate.</i></param>
        /// <returns>🔄 <i>A new vector with component-wise minimums.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec3I<T> Min(
            Vec3I<T> a,
            Vec3I<T> b
            )
            => new(
                T.Min(a.X, b.X),
                T.Min(a.Y, b.Y),
                T.Min(a.Z, b.Z)
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔄 Determines component-wise maximum values across two vector instances.</summary>
        /// <param name="a">📦 <i>First vector instance to evaluate.</i></param>
        /// <param name="b">📦 <i>Second vector instance to evaluate.</i></param>
        /// <returns>🔄 <i>A new vector with component-wise maximums.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec3I<T> Max(
            Vec3I<T> a,
            Vec3I<T> b
            )
            => new(
                T.Max(a.X, b.X),
                T.Max(a.Y, b.Y),
                T.Max(a.Z, b.Z)
        );

        // ════════════════════════════════════════════════════════════════════════════════
        // OPERATORS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔄 Adds two vector instances component-wise.</summary>
        /// <param name="a">📦 <i>First vector operand.</i></param>
        /// <param name="b">📦 <i>Second vector operand.</i></param>
        /// <returns>🔄 <i>Sum vector result.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec3I<T> operator
            +  (Vec3I<T> a, Vec3I<T> b)
            => a.Add(b);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔄 Subtracts the second vector operand from the first component-wise.</summary>
        /// <param name="a">📦 <i>Minuend vector operand.</i></param>
        /// <param name="b">📦 <i>Subtrahend vector operand.</i></param>
        /// <returns>🔄 <i>Difference vector result.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec3I<T> operator
            -  (Vec3I<T> a, Vec3I<T> b)
            => a.Sub(b);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔄 Negates all components of a vector instance.</summary>
        /// <param name="a">📦 <i>Target vector operand.</i></param>
        /// <returns>🔄 <i>Negated vector result.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec3I<T> operator
            -  (Vec3I<T> a)
            => a.Negate();

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔄 Multiplies vector components by a scalar factor.</summary>
        /// <param name="a">📦 <i>Vector operand.</i></param>
        /// <param name="scalar">📦 <i>Scalar operand.</i></param>
        /// <returns>🔄 <i>Scaled vector result.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec3I<T> operator
            *  (Vec3I<T> a, T scalar)
            => a.Scale(scalar);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔄 Multiplies vector components by a scalar factor.</summary>
        /// <param name="scalar">📦 <i>Scalar operand.</i></param>
        /// <param name="a">📦 <i>Vector operand.</i></param>
        /// <returns>🔄 <i>Scaled vector result.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec3I<T> operator
            *  (T scalar, Vec3I<T> a)
            => a.Scale(scalar);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔄 Divides vector components by a scalar factor.</summary>
        /// <param name="a">📦 <i>Vector dividend.</i></param>
        /// <param name="scalar">📦 <i>Scalar divisor.</i></param>
        /// <returns>🔄 <i>Divided vector result.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec3I<T> operator
            /  (Vec3I<T> a, T scalar)
            => new(
                a.X / scalar,
                a.Y / scalar,
                a.Z / scalar
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚩 Evaluates component-wise equality between two vector instances.</summary>
        /// <param name="a">📦 <i>First vector to compare.</i></param>
        /// <param name="b">📦 <i>Second vector to compare.</i></param>
        /// <returns>🚩 <i>True if X, Y, and Z components are equal; otherwise false.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator
            ==(Vec3I<T> a, Vec3I<T> b)
            => a.Equals(b);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚩 Evaluates component-wise inequality between two vector instances.</summary>
        /// <param name="a">📦 <i>First vector to compare.</i></param>
        /// <param name="b">📦 <i>Second vector to compare.</i></param>
        /// <returns>🚩 <i>True if any component differs; otherwise false.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator
            !=(Vec3I<T> a, Vec3I<T> b)
            => !a.Equals(b);

        // ════════════════════════════════════════════════════════════════════════════════
        // EQUALITY / DIAGNOSTICS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚩 Evaluates equality against another vector of the same numeric component type.</summary>
        /// <param name="other">📦 <i>Target vector instance to compare.</i></param>
        /// <returns>🚩 <i>True if X, Y, and Z components match; otherwise false.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(Vec3I<T> other)
            => X == other.X
            && Y == other.Y
            && Z == other.Z;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public override bool Equals(object? obj)
            => obj is Vec3I<T> other
            && Equals(other);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public override int GetHashCode()
            => HashCode.Combine(
                X,
                Y,
                Z
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public override string ToString()
            => $"({X}, {Y}, {Z})";
    }
}