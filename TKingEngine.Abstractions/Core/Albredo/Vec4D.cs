/*using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace TKingEngine.Abstractions.Core.Mathematics
{
    // ════════════════════════════════════════════════════════════════════════════════
    // VECTOR 4D (GPU LAYOUT)
    // ════════════════════════════════════════════════════════════════════════════════
    /// <summary>
    ///     📋 Sequential 4D vector layout using 32-bit floating-point components, optimized for GPU memory buffers.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         This structure follows a strict sequential memory layout to ensure predictable alignment
    ///         and direct interoperability when transferring data to native graphics APIs and shader uniforms.
    ///     </para>
    ///     <para>
    ///         ⚠️ Intended exclusively for <b>GPU data transport</b> and memory layout mapping.
    ///         For general gameplay, physics, and CPU-side mathematics, use <see cref="Vec4D{T}"/>.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="Vec4D{T}"/>
    ///     </para>
    /// </remarks>
    [StructLayout(LayoutKind.Sequential)]
    public struct Vec4D
    {
        /// <summary>📦 The X Component - Horizontal position component value.</summary>
        public float X;
        /// <summary>📦 The Y Component - Vertical position component value.</summary>
        public float Y;
        /// <summary>📦 The Z Component - Depth position component value.</summary>
        public float Z;
        /// <summary>📦 The W Component - Width position component value.</summary>
        public float W;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="Vec4D"/> struct with specified component values.
        /// </summary>
        /// <param name="x">📦 <i>Initial X horizontal vector component value.</i></param>
        /// <param name="y">📦 <i>Initial Y vertical vector component value.</i></param>
        /// <param name="z">📦 <i>Initial Z depth vector component value.</i></param>
        /// <param name="w">📦 <i>Initial W width vector component value.</i></param>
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

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚀 Gets a vector instance with all components set to zero.</summary>
        public static Vec4D Zero
            => new(
                0f,
                0f,
                0f,
                0f
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚀 Gets a vector instance with all components set to one.</summary>
        public static Vec4D One
            => new(
                1f,
                1f,
                1f,
                1f
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public override readonly string ToString()
            => $"({X}, {Y}, {Z}, {W})";
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // VECTOR 4D (GENERIC / CPU MATH)
    // ════════════════════════════════════════════════════════════════════════════════
    /// <summary>
    ///     📋 Generic immutable 4D vector structure designed for CPU-side mathematical operations.
    /// </summary>
    /// <typeparam name="T">The numeric component type implementing <see cref="INumber{TSelf}"/>.</typeparam>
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
    ///         <seealso cref="Vec4D"/>
    ///         <seealso cref="Vec3D{T}"/>
    ///     </para>
    /// </remarks>
    public readonly struct Vec4D<T> :
        IEquatable<Vec4D<T>> where T :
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
        // CONSTRUTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="Vec4D{T}"/> struct with individual scalar components.
        /// </summary>
        /// <param name="x">📦 <i>Initial X horizontal scalar component value.</i></param>
        /// <param name="y">📦 <i>Initial Y vertical scalar component value.</i></param>
        /// <param name="z">📦 <i>Initial Z depth scalar component value.</i></param>
        /// <param name="w">📦 <i>Initial W width scalar component value.</i></param>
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

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="Vec4D{T}"/> struct from a 3D vector and an explicit W component.
        /// </summary>
        /// <param name="xyz">📦 <i>Source 3D vector providing the X, Y, and Z components.</i></param>
        /// <param name="w">📦 <i>Explicit W component value used for homogeneous coordinates.</i></param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec4D(Vec3D<T> xyz, T w) :
            this(xyz.X, xyz.Y, xyz.Z, w) { }

        // ════════════════════════════════════════════════════════════════════════════════
        // STATIC CONSTANTS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚀 Gets a vector with all components set to zero.</summary>
        public static Vec4D<T> Zero
            => new(
                T.Zero,
                T.Zero,
                T.Zero,
                T.Zero
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚀 Gets a vector with all components set to one.</summary>
        public static Vec4D<T> One
            => new(
                T.One,
                T.One,
                T.One,
                T.One
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🧭 Gets the unit vector pointing along the X-axis.</summary>
        public static Vec4D<T> UnitX
            => new(
                T.One,
                T.Zero,
                T.Zero,
                T.Zero
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🧭 Gets the unit vector pointing along the Y-axis.</summary>
        public static Vec4D<T> UnitY
            => new(
                T.Zero,
                T.One,
                T.Zero,
                T.Zero
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🧭 Gets the unit vector pointing along the Z-axis.</summary>
        public static Vec4D<T> UnitZ
            => new(
                T.Zero,
                T.Zero,
                T.One,
                T.Zero
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🧭 Gets the unit vector pointing along the W-axis.</summary>
        public static Vec4D<T> UnitW
            => new(
                T.Zero,
                T.Zero,
                T.Zero,
                T.One
        );

        // ════════════════════════════════════════════════════════════════════════════════
        // SWIZZLING
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🧭 Gets the X, Y, and Z components as a <see cref="Vec3D{T}"/>, dropping W.</summary>
        public Vec3D<T> Xyz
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
        public Vec4D<T> Add(Vec4D<T> other)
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
        public Vec4D<T> Sub(Vec4D<T> other)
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
        public Vec4D<T> Scale(T scalar)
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
        public Vec4D<T> Negate()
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
        /// <summary>
        ///     🔍 Computes the dot product of this vector and another.
        /// </summary>
        /// <param name="other">📦 <i>The second vector operand.</i></param>
        /// <returns>🔍 <i>The scalar dot product result.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T Dot(Vec4D<T> other)
            => X * other.X
             + Y * other.Y
             + Z * other.Z
             + W * other.W;

        // ════════════════════════════════════════════════════════════
        // LENGTH / NORMALIZATION
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚀 Computes the squared magnitude of the vector.
        /// </summary>
        /// <remarks>
        ///     Avoids square root calculations and is faster for distance threshold checks.
        /// </remarks>
        /// <returns>🚀 <i>The squared magnitude of the vector.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T LengthSquared()
            => X * X
             + Y * Y
             + Z * Z
             + W * W;

        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚀 Computes the magnitude (length) of the vector.
        /// </summary>
        /// <remarks>
        ///     ⚠️ Internally promotes components to <see cref="double"/> to compute the square root,
        ///     converting the result back to <typeparamref name="T"/>. This avoids adding an
        ///     <c>IRootFunctions&lt;T&gt;</c> interface constraint to <typeparamref name="T"/>.
        /// </remarks>
        /// <returns>🚀 <i>The scalar length of the vector.</i></returns>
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
        ///     🚀 Calculates a unit-length vector pointing in the same direction.
        /// </summary>
        /// <remarks>
        ///     If the vector length is zero, returns <see cref="Zero"/> to prevent division-by-zero errors.
        /// </remarks>
        /// <returns>🚀 <i>A normalized unit vector, or <see cref="Zero"/> if length is 0.</i></returns>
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
        /// <summary>
        ///     🔍 Computes the Euclidean distance to another vector.
        /// </summary>
        /// <param name="other">📦 <i>The target vector.</i></param>
        /// <returns>🔍 <i>The distance between the two vectors.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T Distance(Vec4D<T> other)
            => Sub(other).Length();

        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔍 Computes the squared Euclidean distance to another vector.
        /// </summary>
        /// <param name="other">📦 <i>The target vector.</i></param>
        /// <returns>🔍 <i>The squared distance between the two vectors.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T DistanceSquared(Vec4D<T> other)
            => Sub(other).LengthSquared();

        // ════════════════════════════════════════════════════════════
        // INTERPOLATION / UTILITY
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Linearly interpolates between two vectors based on an interpolant factor.
        /// </summary>
        /// <param name="a">📦 <i>The start vector at t = 0.</i></param>
        /// <param name="b">📦 <i>The end vector at t = 1.</i></param>
        /// <param name="t">📦 <i>The interpolation factor.</i></param>
        /// <returns>🔄 <i>The linearly interpolated vector.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec4D<T> Lerp(
            Vec4D<T> a,
            Vec4D<T> b,
            T        t
            )
            => new(
                a.X + (b.X - a.X) * t,
                a.Y + (b.Y - a.Y) * t,
                a.Z + (b.Z - a.Z) * t,
                a.W + (b.W - a.W) * t
        );

        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Reflects this vector off a surface defined by the specified normal vector.
        /// </summary>
        /// <remarks>
        ///     ⚠️ <paramref name="normal"/> MUST be normalized prior to calling this method.
        /// </remarks>
        /// <param name="normal">🧭 <i>The normalized surface normal vector.</i></param>
        /// <returns>🔄 <i>The reflected vector.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec4D<T> Reflect(Vec4D<T> normal)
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

        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Clamps each vector component between corresponding minimum and maximum bounds.
        /// </summary>
        /// <param name="min">📦 <i>The vector containing lower component bounds.</i></param>
        /// <param name="max">📦 <i>The vector containing upper component bounds.</i></param>
        /// <returns>🔄 <i>A new vector with clamped components.</i></returns>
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
        /// <summary>
        ///     🔄 Computes the component-wise minimum of two vectors.
        /// </summary>
        /// <param name="a">📦 <i>The first vector operand.</i></param>
        /// <param name="b">📦 <i>The second vector operand.</i></param>
        /// <returns>🔄 <i>A vector containing the minimum component values.</i></returns>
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
        /// <summary>
        ///     🔄 Computes the component-wise maximum of two vectors.
        /// </summary>
        /// <param name="a">📦 <i>The first vector operand.</i></param>
        /// <param name="b">📦 <i>The second vector operand.</i></param>
        /// <returns>🔄 <i>A vector containing the maximum component values.</i></returns>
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
        /// <summary>🔄 Adds two vector instances component-wise.</summary>
        /// <param name="a">First vector operand.</param>
        /// <param name="b">Second vector operand.</param>
        /// <returns>🔄 Sum vector result.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec4D<T> operator
            +  (Vec4D<T> a, Vec4D<T> b)
            => a.Add(b);

        // ════════════════════════════════════════════════════════════
        /// <summary>🔄 Subtracts the second vector operand from the first component-wise.</summary>
        /// <param name="a">Minuend vector operand.</param>
        /// <param name="b">Subtrahend vector operand.</param>
        /// <returns>🔄 Difference vector result.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec4D<T> operator
            -  (Vec4D<T> a, Vec4D<T> b)
            => a.Sub(b);

        // ════════════════════════════════════════════════════════════
        /// <summary>🔄 Negates all components of a vector instance.</summary>
        /// <param name="a">Target vector operand.</param>
        /// <returns>🔄 Negated vector result.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec4D<T> operator
            -  (Vec4D<T> a)
            => a.Negate();

        // ════════════════════════════════════════════════════════════
        /// <summary>🔄 Multiplies vector components by a scalar factor.</summary>
        /// <param name="a">Vector operand.</param>
        /// <param name="scalar">Scalar operand.</param>
        /// <returns>🔄 Scaled vector result.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec4D<T> operator
            *  (Vec4D<T> a, T scalar)
            => a.Scale(scalar);

        // ════════════════════════════════════════════════════════════
        /// <summary>🔄 Multiplies vector components by a scalar factor.</summary>
        /// <param name="scalar">Scalar operand.</param>
        /// <param name="a">Vector operand.</param>
        /// <returns>🔄 Scaled vector result.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec4D<T> operator
            *  (T scalar, Vec4D<T> a)
            => a.Scale(scalar);

        // ════════════════════════════════════════════════════════════
        /// <summary>🔄 Divides vector components by a scalar factor.</summary>
        /// <param name="a">Vector dividend.</param>
        /// <param name="scalar">Scalar divisor.</param>
        /// <returns>🔄 Divided vector result.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec4D<T> operator
            /  (Vec4D<T> a, T scalar)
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
            == (Vec4D<T> a, Vec4D<T> b)
            => a.Equals(b);

        // ════════════════════════════════════════════════════════════
        /// <summary>🚩 Evaluates component-wise inequality between two vector instances.</summary>
        /// <param name="a">First vector to compare.</param>
        /// <param name="b">Second vector to compare.</param>
        /// <returns>🚩 True if any component differs; otherwise false.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator
            != (Vec4D<T> a, Vec4D<T> b)
            => !a.Equals(b);

        // ════════════════════════════════════════════════════════════
        // EQUALITY / DIAGNOSTICS
        // ════════════════════════════════════════════════════════════
        /// <summary>🚩 Evaluates equality against another vector of the same numeric component type.</summary>
        /// <param name="other">Target vector instance to compare.</param>
        /// <returns>🚩 True if X, Y, Z, and W components match; otherwise false.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(Vec4D<T> other)
            => X == other.X
            && Y == other.Y
            && Z == other.Z
            && W == other.W;

        // ════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public override bool Equals(object? obj)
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
*/