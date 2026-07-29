/*using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace TKingEngine.Abstractions.Core.Mathematics
{
    // ════════════════════════════════════════════════════════════════════════════════
    // VECTOR 3D (GPU LAYOUT)
    // ════════════════════════════════════════════════════════════════════════════════
    /// <summary>
    ///     📋 <b>Sequential 3D float vector layout</b> designed for native GPU buffer packing and vertex attribute transport.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         This value type guarantees a contiguous sequential byte arrangement (<c>x, y, z</c>) matching standard 32-bit floating-point GPU vertex formats.
    ///     </para>
    ///     <para>
    ///         It is explicitly tailored as an interop data structure for native graphics APIs rather than CPU gameplay calculations.
    ///     </para>
    ///     <para>
    ///         ⚠️ Dedicated to GPU data transport. For generic CPU-side vector algebra, use <see cref="Vec3D{T}"/>.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="Vec3D{T}"/>
    ///     </para>
    /// </remarks>
    [StructLayout(LayoutKind.Sequential)]
    public struct Vec3D
    {
        /// <summary>📦 The X Component - Horizontal position component value.</summary>
        public float X;
        /// <summary>📦 The Y Component - Vertical position component value.</summary>
        public float Y;
        /// <summary>📦 The Z Component - Depth position component value.</summary>
        public float Z;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="Vec3D"/> struct with specified component values.
        /// </summary>
        /// <param name="x">📦 <i>Initial X horizontal vector component value.</i></param>
        /// <param name="y">📦 <i>Initial Y vertical vector component value.</i></param>
        /// <param name="z">📦 <i>Initial Z depth vector component value.</i></param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec3D(
            float x,
            float y,
            float z
            )
        {
            X = x;
            Y = y;
            Z = z;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚀 Gets a vector instance with all components set to zero.</summary>
        public static Vec3D Zero
            => new(
                0f,
                0f,
                0f
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚀 Gets a vector instance with all components set to one.</summary>
        public static Vec3D One
            => new(
                1f,
                1f,
                1f
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public override readonly string ToString()
            => $"({X}, {Y}, {Z})";
    }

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
    ///         <seealso cref="Vec3D"/>
    ///     </para>
    /// </remarks>
    public readonly struct Vec3D<T> :
        IEquatable<Vec3D<T>> where T :
        INumber<T>
    {
        /// <summary>📦 The X Component - Immutable horizontal component value.</summary>
        public readonly T X;
        /// <summary>📦 The Y Component - Immutable vertical component value.</summary>
        public readonly T Y;
        /// <summary>📦 The Z Component - Immutable depth component value.</summary>
        public readonly T Z;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="Vec3D{T}"/> struct with specified scalar component values.
        /// </summary>
        /// <param name="x">📦 <i>Horizontal scalar component value.</i></param>
        /// <param name="y">📦 <i>Vertical scalar component value.</i></param>
        /// <param name="z">📦 <i>Depth scalar component value.</i></param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec3D(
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
        public static Vec3D<T> Zero
            => new(
                T.Zero,
                T.Zero,
                T.Zero
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚀 Gets a vector instance with all components set to one.</summary>
        public static Vec3D<T> One 
            => new(
                T.One,
                T.One,
                T.One
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🧭 Gets a unit vector pointing along the positive X-axis.</summary>
        public static Vec3D<T> UnitX
            => new(
                T.One,
                T.Zero,
                T.Zero
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🧭 Gets a unit vector pointing along the positive Y-axis.</summary>
        public static Vec3D<T> UnitY
            => new(
                T.Zero,
                T.One,
                T.Zero
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🧭 Gets a unit vector pointing along the positive Z-axis.</summary>
        public static Vec3D<T> UnitZ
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
        public Vec3D<T> Add(Vec3D<T> other)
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
        public Vec3D<T> Sub(Vec3D<T> other)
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
        public Vec3D<T> Scale(T scalar)
            => new(
                X * scalar,
                Y * scalar,
                Z * scalar
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔄 Inverts the sign of all vector components.</summary>
        /// <returns>🔄 <i>A new vector with component-wise negated values.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec3D<T> Negate()
            => new(
                -X,
                -Y,
                -Z
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔄 Converts each component value to its absolute magnitude.</summary>
        /// <returns>🔄 <i>A new vector containing absolute component values.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec3D<T> Abs()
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
        public T Dot(Vec3D<T> other)
            => X * other.X
             + Y * other.Y
             + Z * other.Z;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>👋 Calculates the 3D vector cross product against another instance, producing a vector orthogonal to both operands.</summary>
        /// <param name="other">📦 <i>The target vector operand for cross product calculation.</i></param>
        /// <returns>👋 <i>A new vector representing the perpendicular cross product direction.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec3D<T> Cross(Vec3D<T> other)
            => new(
                Y * other.Z - Z * other.Y,
                Z * other.X - X * other.Z,
                X * other.Y - Y * other.X
        );

        // ════════════════════════════════════════════════════════════════════════════════
        // LENGTH / NORMALIZATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚀 Calculates the squared length magnitude of the vector to avoid square root computation overhead.</summary>
        /// <returns>🚀 <i>The squared vector magnitude value.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T LengthSquared()
            => X * X
             + Y * Y
             + Z * Z;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚀 Calculates the exact length (magnitude) of the vector.</summary>
        /// <returns>🚀 <i>The length of the vector cast back to component type <typeparamref name="T"/>.</i></returns>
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

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚀 Normalizes the vector into a unit-length vector pointing in the same direction.</summary>
        /// <returns>🚀 <i>A unit vector with length 1.0, or <see cref="Zero"/> if the length is zero.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec3D<T> Normalize()
        {
            T length = Length();
            return length == T.Zero ? Zero :
                new Vec3D<T>(
                    X / length,
                    Y / length,
                    Z / length
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DISTANCE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔍 Calculates the Euclidean distance between this vector coordinate and another target point.</summary>
        /// <param name="other">📦 <i>The target coordinate vector instance.</i></param>
        /// <returns>🔍 <i>The distance scalar value.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T Distance(Vec3D<T> other)
            => Sub(other).Length();

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔍 Calculates the squared distance between this vector coordinate and another target point.</summary>
        /// <param name="other">📦 <i>The target coordinate vector instance.</i></param>
        /// <returns>🔍 <i>The squared distance scalar value.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T DistanceSquared(Vec3D<T> other)
            => Sub(other).LengthSquared();

        // ════════════════════════════════════════════════════════════════════════════════
        // INTERPOLATION / UTILITY
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔄 Performs linear interpolation between two vector endpoints given an interpolation weight factor.</summary>
        /// <param name="a">📦 <i>The start boundary vector instance.</i></param>
        /// <param name="b">📦 <i>The target boundary vector instance.</i></param>
        /// <param name="t">📦 <i>Interpolation weight factor ranging from 0.0 to 1.0.</i></param>
        /// <returns>🔄 <i>The linearly interpolated vector result.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec3D<T> Lerp(
            Vec3D<T> a,
            Vec3D<T> b,
            T        t
            )
            => new(
                a.X + (b.X - a.X) * t,
                a.Y + (b.Y - a.Y) * t,
                a.Z + (b.Z - a.Z) * t
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔄 Calculates the reflection trajectory vector off a surface defined by the provided normal vector.</summary>
        /// <param name="normal">🧭 <i>The normalized surface normal vector instance.</i></param>
        /// <returns>🔄 <i>The reflected directional vector.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec3D<T> Reflect(Vec3D<T> normal)
        {
            T two = T.One + T.One;
            T dot = Dot(normal);

            return Sub(
                normal.Scale(
                    two *
                    dot
                )
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔄 Restricts each vector component within specified minimum and maximum boundary vectors.</summary>
        /// <param name="min">📦 <i>Lower component bounds.</i></param>
        /// <param name="max">📦 <i>Upper component bounds.</i></param>
        /// <returns>🔄 <i>A new clamped vector instance.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec3D<T> Clamp(
            Vec3D<T> min,
            Vec3D<T> max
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
        public static Vec3D<T> Min(
            Vec3D<T> a,
            Vec3D<T> b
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
        public static Vec3D<T> Max(
            Vec3D<T> a,
            Vec3D<T> b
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
        public static Vec3D<T> operator
            +  (Vec3D<T> a, Vec3D<T> b)
            => a.Add(b);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔄 Subtracts the second vector operand from the first component-wise.</summary>
        /// <param name="a">📦 <i>Minuend vector operand.</i></param>
        /// <param name="b">📦 <i>Subtrahend vector operand.</i></param>
        /// <returns>🔄 <i>Difference vector result.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec3D<T> operator
            -  (Vec3D<T> a, Vec3D<T> b)
            => a.Sub(b);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔄 Negates all components of a vector instance.</summary>
        /// <param name="a">📦 <i>Target vector operand.</i></param>
        /// <returns>🔄 <i>Negated vector result.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec3D<T> operator
            -  (Vec3D<T> a)
            => a.Negate();

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔄 Multiplies vector components by a scalar factor.</summary>
        /// <param name="a">📦 <i>Vector operand.</i></param>
        /// <param name="scalar">📦 <i>Scalar operand.</i></param>
        /// <returns>🔄 <i>Scaled vector result.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec3D<T> operator
            *  (Vec3D<T> a, T scalar)
            => a.Scale(scalar);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔄 Multiplies vector components by a scalar factor.</summary>
        /// <param name="scalar">📦 <i>Scalar operand.</i></param>
        /// <param name="a">📦 <i>Vector operand.</i></param>
        /// <returns>🔄 <i>Scaled vector result.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec3D<T> operator
            *  (T scalar, Vec3D<T> a)
            => a.Scale(scalar);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔄 Divides vector components by a scalar factor.</summary>
        /// <param name="a">📦 <i>Vector dividend.</i></param>
        /// <param name="scalar">📦 <i>Scalar divisor.</i></param>
        /// <returns>🔄 <i>Divided vector result.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec3D<T> operator
            /  (Vec3D<T> a, T scalar)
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
            ==(Vec3D<T> a, Vec3D<T> b)
            => a.Equals(b);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚩 Evaluates component-wise inequality between two vector instances.</summary>
        /// <param name="a">📦 <i>First vector to compare.</i></param>
        /// <param name="b">📦 <i>Second vector to compare.</i></param>
        /// <returns>🚩 <i>True if any component differs; otherwise false.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator
            !=  (Vec3D<T> a, Vec3D<T> b)
            => !a.Equals(b);

        // ════════════════════════════════════════════════════════════════════════════════
        // EQUALITY / DIAGNOSTICS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚩 Evaluates equality against another vector of the same numeric component type.</summary>
        /// <param name="other">📦 <i>Target vector instance to compare.</i></param>
        /// <returns>🚩 <i>True if X, Y, and Z components match; otherwise false.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(Vec3D<T> other)
            => X == other.X
            && Y == other.Y
            && Z == other.Z;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public override bool Equals(object? obj)
            => obj is Vec3D<T> other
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
*/