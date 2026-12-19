using System.Numerics;
using System.Runtime.CompilerServices;

using TKingEngine.Mathematics.Albredo.Vector3;

namespace TKingEngine.Mathematics.Albredo.Vector4
{
    /// <summary>
    ///     📋 Generic immutable 4D vector structure designed for CPU-side mathematical operations.
    /// </summary>
    /// <typeparam name="T">The numeric component type implementing <see cref="IFloatingPointIeee754{TSelf}"/>.</typeparam>
    /// <remarks>
    ///     <para>
    ///         Designed for gameplay mechanics, physics calculations, and general algebra on the CPU.
    ///         This structure operates independently of external graphics libraries or native math assemblies,
    ///         relying entirely on standard .NET Generic Math interfaces.
    ///     </para>
    ///     <para>
    ///         Common usages include:
    ///         <list type="bullet">
    ///             <item><description>Homogeneous coordinate transformations (Transform · Vec4).</description></item>
    ///             <item><description>RGBA color vector math.</description></item>
    ///             <item><description>Shader parameters.</description></item>
    ///             <item><description>Quaternion-adjacent spatial math.</description></item>
    ///         </list>
    ///     </para>
    ///     <para>
    ///         ⚠️ A binary cross product is intentionally omitted because cross products are not uniquely defined
    ///         in 4D space without an additional vector operand (requiring exterior algebra).
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="Vec4"/>
    ///         <seealso cref="Vec4F{T}"/>
    ///     </para>
    /// </remarks>
    public readonly struct Vec4I<T> :
        IEquatable<Vec4I<T>> where T :
        INumber<T>
    {
        /// <summary>📦 The X Component - Immutable horizontal component value.</summary>
        public readonly T X;
        /// <summary>📦 The Y Component - Immutable vertical component value.</summary>
        public readonly T Y;
        /// <summary>📦 The Z Component - Immutable depth component value.</summary>
        public readonly T Z;
        /// <summary>📦 The W component - Immutable width component value.</summary>
        public readonly T W;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="Vec4I{T}"/> struct with individual scalar components.
        /// </summary>
        /// <param name="x">📦 <i>Initial X horizontal scalar component value.</i></param>
        /// <param name="y">📦 <i>Initial Y vertical scalar component value.</i></param>
        /// <param name="z">📦 <i>Initial Z depth scalar component value.</i></param>
        /// <param name="w">📦 <i>Initial W width scalar component value.</i></param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec4I(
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

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="Vec4I{T}"/> struct from a 3D vector and an explicit W component.
        /// </summary>
        /// <param name="xyz">📦 <i>Source 3D vector providing the X, Y, and Z components.</i></param>
        /// <param name="w">📦 <i>Explicit W component value used for homogeneous coordinates.</i></param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec4I(Vec3I<T> xyz, T w) :
            this(xyz.X, xyz.Y, xyz.Z, w)
        { }

        // ════════════════════════════════════════════════════════════════════════════════
        // STATIC CONSTANTS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚀 Gets a vector with all components set to zero.</summary>
        public static Vec4I<T> Zero
            => new(
                T.Zero,
                T.Zero,
                T.Zero,
                T.Zero
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚀 Gets a vector with all components set to one.</summary>
        public static Vec4I<T> One
            => new(
                T.One,
                T.One,
                T.One,
                T.One
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🧭 Gets the unit vector pointing along the X-axis.</summary>
        public static Vec4I<T> UnitX
            => new(
                T.One,
                T.Zero,
                T.Zero,
                T.Zero
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🧭 Gets the unit vector pointing along the Y-axis.</summary>
        public static Vec4I<T> UnitY
            => new(
                T.Zero,
                T.One,
                T.Zero,
                T.Zero
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🧭 Gets the unit vector pointing along the Z-axis.</summary>
        public static Vec4I<T> UnitZ
            => new(
                T.Zero,
                T.Zero,
                T.One,
                T.Zero
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🧭 Gets the unit vector pointing along the W-axis.</summary>
        public static Vec4I<T> UnitW
            => new(
                T.Zero,
                T.Zero,
                T.Zero,
                T.One
        );

        // ════════════════════════════════════════════════════════════════════════════════
        // SWIZZLING
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🧭 Gets the X, Y, and Z components as a <see cref="Vec3I{T}"/>, dropping W.</summary>
        public Vec3I<T> Xyz
            => new(
                X,
                Y,
                Z
        );

        // ════════════════════════════════════════════════════════════════════════════════
        // CORE ALGEBRA (IMMUTABLE STYLE)
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Calculates the component-wise sum of this vector and another.
        /// </summary>
        /// <param name="other">📦 <i>The vector to add.</i></param>
        /// <returns>🔄 <i>A new vector representing the sum.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec4I<T> Add(Vec4I<T> other)
            => new(
                X + other.X,
                Y + other.Y,
                Z + other.Z,
                W + other.W
        );

        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Calculates the component-wise difference between this vector and another.
        /// </summary>
        /// <param name="other">📦 <i>The vector to subtract.</i></param>
        /// <returns>🔄 <i>A new vector representing the difference.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec4I<T> Sub(Vec4I<T> other)
            => new(
                X - other.X,
                Y - other.Y,
                Z - other.Z,
                W - other.W
        );

        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Scales each component of this vector by a scalar factor.
        /// </summary>
        /// <param name="scalar">📦 <i>The scalar value to multiply.</i></param>
        /// <returns>🔄 <i>A new scaled vector.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec4I<T> Scale(T scalar)
            => new(
                X * scalar,
                Y * scalar,
                Z * scalar,
                W * scalar
        );

        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Negates each component of this vector.
        /// </summary>
        /// <returns>🔄 <i>A new negated vector.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec4I<T> Negate()
            => new(
                -X,
                -Y,
                -Z,
                -W
        );

        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Returns a vector containing the component-wise absolute values.
        /// </summary>
        /// <returns>🔄 <i>A new vector with non-negative components.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec4I<T> Abs()
            => new(
                T.Abs(X),
                T.Abs(Y),
                T.Abs(Z),
                T.Abs(W)
        );

        // ════════════════════════════════════════════════════════════
        // PRODUCTS
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔍 Computes the dot product of this vector and another.
        /// </summary>
        /// <param name="other">📦 <i>The second vector operand.</i></param>
        /// <returns>🔍 <i>The scalar dot product result.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T Dot(Vec4I<T> other)
            => X * other.X
             + Y * other.Y
             + Z * other.Z
             + W * other.W;

        // ════════════════════════════════════════════════════════════
        // UTILITY
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Clamps each vector component between corresponding minimum and maximum bounds.
        /// </summary>
        /// <param name="min">📦 <i>The vector containing lower component bounds.</i></param>
        /// <param name="max">📦 <i>The vector containing upper component bounds.</i></param>
        /// <returns>🔄 <i>A new vector with clamped components.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec4I<T> Clamp(
            Vec4I<T> min,
            Vec4I<T> max
            )
            => new(
                T.Clamp(X, min.X, max.X),
                T.Clamp(Y, min.Y, max.Y),
                T.Clamp(Z, min.Z, max.Z),
                T.Clamp(W, min.W, max.W)
        );

        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Computes the component-wise minimum of two vectors.
        /// </summary>
        /// <param name="a">📦 <i>The first vector operand.</i></param>
        /// <param name="b">📦 <i>The second vector operand.</i></param>
        /// <returns>🔄 <i>A vector containing the minimum component values.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec4I<T> Min(
            Vec4I<T> a,
            Vec4I<T> b
            )
            => new(
                T.Min(a.X, b.X),
                T.Min(a.Y, b.Y),
                T.Min(a.Z, b.Z),
                T.Min(a.W, b.W)
        );

        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Computes the component-wise maximum of two vectors.
        /// </summary>
        /// <param name="a">📦 <i>The first vector operand.</i></param>
        /// <param name="b">📦 <i>The second vector operand.</i></param>
        /// <returns>🔄 <i>A vector containing the maximum component values.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec4I<T> Max(
            Vec4I<T> a,
            Vec4I<T> b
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
        /// <summary>🔄 Adds two vector instances component-wise.</summary>
        /// <param name="a">First vector operand.</param>
        /// <param name="b">Second vector operand.</param>
        /// <returns>🔄 Sum vector result.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec4I<T> operator
            +(Vec4I<T> a, Vec4I<T> b)
            => a.Add(b);

        // ════════════════════════════════════════════════════════════
        /// <summary>🔄 Subtracts the second vector operand from the first component-wise.</summary>
        /// <param name="a">Minuend vector operand.</param>
        /// <param name="b">Subtrahend vector operand.</param>
        /// <returns>🔄 Difference vector result.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec4I<T> operator
            -(Vec4I<T> a, Vec4I<T> b)
            => a.Sub(b);

        // ════════════════════════════════════════════════════════════
        /// <summary>🔄 Negates all components of a vector instance.</summary>
        /// <param name="a">Target vector operand.</param>
        /// <returns>🔄 Negated vector result.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec4I<T> operator
            -(Vec4I<T> a)
            => a.Negate();

        // ════════════════════════════════════════════════════════════
        /// <summary>🔄 Multiplies vector components by a scalar factor.</summary>
        /// <param name="a">Vector operand.</param>
        /// <param name="scalar">Scalar operand.</param>
        /// <returns>🔄 Scaled vector result.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec4I<T> operator
            *(Vec4I<T> a, T scalar)
            => a.Scale(scalar);

        // ════════════════════════════════════════════════════════════
        /// <summary>🔄 Multiplies vector components by a scalar factor.</summary>
        /// <param name="scalar">Scalar operand.</param>
        /// <param name="a">Vector operand.</param>
        /// <returns>🔄 Scaled vector result.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec4I<T> operator
            *(T scalar, Vec4I<T> a)
            => a.Scale(scalar);

        // ════════════════════════════════════════════════════════════
        /// <summary>🔄 Divides vector components by a scalar factor.</summary>
        /// <param name="a">Vector dividend.</param>
        /// <param name="scalar">Scalar divisor.</param>
        /// <returns>🔄 Divided vector result.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec4I<T> operator
            /(Vec4I<T> a, T scalar)
            => new(
                a.X / scalar,
                a.Y / scalar,
                a.Z / scalar,
                a.W / scalar
        );

        // ════════════════════════════════════════════════════════════
        /// <summary>🚩 Evaluates component-wise equality between two vector instances.</summary>
        /// <param name="a">First vector to compare.</param>
        /// <param name="b">Second vector to compare.</param>
        /// <returns>🚩 True if X, Y, Z, and W components are equal; otherwise false.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator
            ==(Vec4I<T> a, Vec4I<T> b)
            => a.Equals(b);

        // ════════════════════════════════════════════════════════════
        /// <summary>🚩 Evaluates component-wise inequality between two vector instances.</summary>
        /// <param name="a">First vector to compare.</param>
        /// <param name="b">Second vector to compare.</param>
        /// <returns>🚩 True if any component differs; otherwise false.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator
            !=(Vec4I<T> a, Vec4I<T> b)
            => !a.Equals(b);

        // ════════════════════════════════════════════════════════════
        // EQUALITY / DIAGNOSTICS
        // ════════════════════════════════════════════════════════════
        /// <summary>🚩 Evaluates equality against another vector of the same numeric component type.</summary>
        /// <param name="other">Target vector instance to compare.</param>
        /// <returns>🚩 True if X, Y, Z, and W components match; otherwise false.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(Vec4I<T> other)
            => X == other.X
            && Y == other.Y
            && Z == other.Z
            && W == other.W;

        // ════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public override bool Equals(object? obj)
            => obj is Vec4I<T> other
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
