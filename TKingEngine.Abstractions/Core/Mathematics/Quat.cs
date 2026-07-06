using System.Numerics;
using System.Runtime.CompilerServices;

namespace TKingEngine.Abstractions.Core.Mathematics
{
    // ════════════════════════════════════════════════════════════
    // QUATERNION
    // ════════════════════════════════════════════════════════════
    /// <summary>
    ///     📦 Represents a quaternion used for three-dimensional
    ///     rotations and orientations.
    /// </summary>
    /// <typeparam name="T">
    ///     The floating-point component type implementing
    ///     <see cref="IFloatingPointIeee754{TSelf}"/> (e.g. <see cref="float"/>
    ///     or <see cref="double"/>). A pure integer type does not make
    ///     sense here since rotations require trigonometric functions
    ///     and square roots.
    /// </typeparam>
    /// <remarks>
    ///     <para>
    ///         Quaternions provide stable rotational mathematics and
    ///         avoid gimbal lock, making them the preferred choice for
    ///         animation and camera systems. This type has zero
    ///         dependency on any external math library — only the
    ///         built-in .NET Generic Math interfaces are used.
    ///     </para>
    ///
    ///     <list type="bullet">
    ///         <item><description>Object orientation</description></item>
    ///         <item><description>Camera rotation</description></item>
    ///         <item><description>Smooth interpolation (Slerp)</description></item>
    ///         <item><description>Animation blending</description></item>
    ///     </list>
    ///
    ///     <para>
    ///         ⚠️ There is intentionally no GPU-layout counterpart
    ///         (unlike <see cref="Vec2D"/>/<see cref="Vec3D"/>/<see cref="Vec4D"/>).
    ///         Shaders operate on matrices, not raw quaternions — convert
    ///         via a future <c>ToMatrix()</c> once <c>Mat3X3</c>/<c>Mat4X4</c>
    ///         exist, then upload the matrix to the GPU instead.
    ///     </para>
    ///
    ///     <para>
    ///         ⚠️ Naming collision notice: <see cref="System.Numerics"/>
    ///         already defines a <c>Quaternion</c> type. If a consuming
    ///         file imports both namespaces and references
    ///         <c>Quaternion</c> unqualified, the compiler will report
    ///         CS0104 (ambiguous reference). Qualify the name or rename
    ///         this type if that becomes a problem in practice.
    ///     </para>
    /// </remarks>
    public readonly struct Quat<T> :
        IEquatable<Quat<T>>
        where T :
        IFloatingPointIeee754<T>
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
        /// <summary>🚀 Initializes a new instance of the <see cref="Quat{T}"/> struct.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Quat(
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

        // ════════════════════════════════════════════════════════════
        // STATIC CONSTANTS
        // ════════════════════════════════════════════════════════════
        /// <summary>🚀 The identity quaternion — represents "no rotation".</summary>
        public static Quat<T> Identity
            => new(
                T.Zero,
                T.Zero,
                T.Zero,
                T.One
        );

        // ════════════════════════════════════════════════════════════
        // FACTORY METHODS
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🏗️ Creates a rotation of <paramref name="angleRadians"/>
        ///     around the given <paramref name="axis"/>.
        /// </summary>
        /// <remarks>⚠️ <paramref name="axis"/> does not need to be pre-normalized — it is normalized internally.</remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Quat<T> FromAxisAngle(Vec3D<T> axis, T angleRadians)
        {
            Vec3D<T> normalizedAxis = axis.Normalize();
            T two  = T.One + T.One;
            T half = angleRadians / two;
            T sin  = T.Sin(half);
            T cos  = T.Cos(half);

            return new Quat<T>(
                normalizedAxis.X * sin,
                normalizedAxis.Y * sin,
                normalizedAxis.Z * sin,
                cos
            );
        }

        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🏗️ Creates a rotation from pitch (X), yaw (Y) and roll (Z)
        ///     angles, given in radians.
        /// </summary>
        /// <remarks>
        ///     ⚠️ Uses the yaw → pitch → roll application order
        ///     (Y then X then Z). If your engine expects a different
        ///     convention, adjust the multiplication order below —
        ///     quaternion composition is not commutative.
        /// </remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Quat<T> FromEuler(
            T pitchX,
            T yawY,
            T rollZ
            )
        {
            Quat<T> qPitch = FromAxisAngle(Vec3D<T>.UnitX, pitchX);
            Quat<T> qYaw   = FromAxisAngle(Vec3D<T>.UnitY, yawY);
            Quat<T> qRoll  = FromAxisAngle(Vec3D<T>.UnitZ, rollZ);

            return qPitch * qYaw * qRoll;
        }

        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🏗️ Creates a rotation that orients an object to face
        ///     <paramref name="forward"/>, with <paramref name="up"/>
        ///     used as the reference for the "up" direction.
        /// </summary>
        /// <remarks>
        ///     ⚠️ Assumes a right-handed basis (<c>right = up × forward</c>).
        ///     Flip the cross product order if your engine uses a
        ///     left-handed convention.
        /// </remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Quat<T> LookRotation(
            Vec3D<T> forward,
            Vec3D<T> up
            )
        {
            Vec3D<T> f = forward.Normalize();
            Vec3D<T> r = up.Cross(f).Normalize();
            Vec3D<T> u = f.Cross(r);

            // ═══ Standard "Shepperd's method" — derive a quaternion from
            // ═══ the three orthonormal basis vectors (matrix columns)
            // ═══ without needing a full Mat3X3/Mat4X4 type.
            T m00 = r.X, m01 = u.X, m02 = f.X;
            T m10 = r.Y, m11 = u.Y, m12 = f.Y;
            T m20 = r.Z, m21 = u.Z, m22 = f.Z;

            T trace   = m00   + m11  + m22;
            T two     = T.One + T.One;
            T quarter = T.One / (two + two);

            if (trace > T.Zero)
            {
                T s = T.CreateChecked(0.5) / T.Sqrt(
                    trace + T.One
                );

                return new Quat<T>(
                    (m21 - m12) * s,
                    (m02 - m20) * s,
                    (m10 - m01) * s,
                    quarter     / s
                );
            }

            if (m00 >= m11 && m00 >= m22)
            {
                T s = two * T.Sqrt(
                    T.One + m00 - m11 - m22
                );

                return new Quat<T>(
                    quarter     * s,
                    (m01 + m10) / s,
                    (m02 + m20) / s,
                    (m21 - m12) / s
                );
            }

            if (m11 >= m22)
            {
                T s = two * T.Sqrt(
                    T.One + m11 - m00 - m22
                );

                return new Quat<T>(
                    (m01 + m10) / s,
                    quarter     * s,
                    (m12 + m21) / s,
                    (m02 - m20) / s
                );
            }
            else
            {
                T s = two * T.Sqrt(
                    T.One + m22 - m00 - m11
                );

                return new Quat<T>(
                    (m02 + m20) / s,
                    (m12 + m21) / s,
                    quarter     * s,
                    (m10 - m01) / s
                );
            }
        }

        // ════════════════════════════════════════════════════════════
        // LENGTH / NORMALIZATION
        // ════════════════════════════════════════════════════════════
        /// <summary>🚀 Returns the squared length of the quaternion (cheap, avoids sqrt).</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T LengthSquared()
            => X * X
             + Y * Y
             + Z * Z
             + W * W;

        // ════════════════════════════════════════════════════════════
        /// <summary>🚀 Returns the length (magnitude) of the quaternion.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T Length()
            => T.Sqrt(LengthSquared());

        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚀 Returns a unit-length quaternion representing the
        ///     same rotation. Returns <see cref="Identity"/> if the
        ///     length is zero, to avoid division-by-zero.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Quat<T> Normalize()
        {
            T length = Length();
            if (length == T.Zero)
                return Identity;

            return new Quat<T>(
                X / length,
                Y / length,
                Z / length,
                W / length
            );
        }

        // ════════════════════════════════════════════════════════════
        // CORE OPERATIONS
        // ════════════════════════════════════════════════════════════
        /// <summary>🔍 Computes the dot product with another quaternion.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T Dot(
            Quat<T> other
            )
            => X * other.X
             + Y * other.Y
             + Z * other.Z
             + W * other.W;

        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Returns the conjugate (X, Y, Z negated). For a
        ///     unit-length quaternion, this equals the inverse rotation.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Quat<T> Conjugate()
            => new(
                -X,
                -Y,
                -Z,
                 W
        );

        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Returns the true inverse rotation. Handles
        ///     non-unit-length quaternions correctly, unlike
        ///     <see cref="Conjugate"/>.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Quat<T> Inverse()
        {
            T lenghtSquared = LengthSquared();
            Quat<T> conjugate = Conjugate();
            return new Quat<T>(
                conjugate.X / lenghtSquared,
                conjugate.Y / lenghtSquared,
                conjugate.Z / lenghtSquared,
                conjugate.W / lenghtSquared
            );
        }

        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Composes this rotation with <paramref name="other"/>,
        ///     applying <paramref name="other"/> first, then this one.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Quat<T> Multiply(
            Quat<T> other
            )
            => new(
            W * other.X + X * other.W + Y * other.Z - Z * other.Y,
            W * other.Y - X * other.Z + Y * other.W + Z * other.X,
            W * other.Z + X * other.Y - Y * other.X + Z * other.W,
            W * other.W - X * other.X - Y * other.Y - Z * other.Z
        );

        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Rotates <paramref name="vector"/> by this quaternion.
        /// </summary>
        /// <remarks>
        ///     🚀 Uses the optimized <c>v + 2·w·(q × v) + 2·(q × (q × v))</c>
        ///     form instead of the full <c>q · v · q⁻¹</c> quaternion
        ///     product, avoiding the cost of building a temporary
        ///     4-component quaternion for the vector.
        /// </remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec3D<T> RotateVector(
            Vec3D<T> vector
            )
        {
            Vec3D<T> qAxis = new(
                X,
                Y,
                Z
            );

            T two = T.One + T.One;

            Vec3D<T> t = qAxis.Cross(vector) * two;

            return vector + (t * W) + qAxis.Cross(t);
        }

        // ════════════════════════════════════════════════════════════
        // INTERPOLATION
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Linearly interpolates between two quaternions and
        ///     re-normalizes the result ("nlerp"). Cheaper than
        ///     <see cref="Slerp"/> but not constant angular velocity.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Quat<T> Lerp(
            Quat<T> a,
            Quat<T> b,
            T       t
            )
        {
            T oneMinusT = T.One - t;

            var result = new Quat<T>(
                a.X * oneMinusT + b.X * t,
                a.Y * oneMinusT + b.Y * t,
                a.Z * oneMinusT + b.Z * t,
                a.W * oneMinusT + b.W * t
            );

            return result.Normalize();
        }

        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Spherically interpolates between two quaternions,
        ///     producing constant angular velocity — the standard
        ///     choice for smooth rotation animation/camera blending.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Quat<T> Slerp(
            Quat<T> a,
            Quat<T> b,
            T       t
            )
        {
            T dot = a.Dot(b);

            // Take the shorter path around the hypersphere.
            if (dot < T.Zero)
            {
                b = new Quat<T>(
                    -b.X,
                    -b.Y,
                    -b.Z,
                    -b.W
                );

                dot = -dot;
            }

            T nearOneThreshold = T.CreateChecked(0.9995);

            // ═══ Nearly identical rotations — fall back to Lerp to avoid
            // ═══ division by a near-zero sinTheta below.
            if (dot > nearOneThreshold)
            {
                return Lerp(
                    a,
                    b,
                    t
                );
            }

            T theta0 = T.Acos(dot);
            T theta  = theta0 * t;

            T sinTheta0 = T.Sin(theta0);
            T sinTheta  = T.Sin(theta);

            T s0 = T.Cos(theta) - dot * sinTheta / sinTheta0;
            T s1 = sinTheta     / sinTheta0;

            return new Quat<T>(
                a.X * s0 + b.X * s1,
                a.Y * s0 + b.Y * s1,
                a.Z * s0 + b.Z * s1,
                a.W * s0 + b.W * s1
            );
        }

        // ════════════════════════════════════════════════════════════
        // OPERATORS
        // ════════════════════════════════════════════════════════════
        /// <summary>🔄 Composes two rotations (see <see cref="Multiply"/>).</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Quat<T> operator *(
            Quat<T> a,
            Quat<T> b
            )
            => a.Multiply(b);

        // ════════════════════════════════════════════════════════════
        /// <summary>🔄 Rotates a vector by a quaternion (see <see cref="RotateVector"/>).</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec3D<T> operator *(
            Quat<T>  q,
            Vec3D<T> v
            )
            => q.RotateVector(v);

        // ════════════════════════════════════════════════════════════
        /// <summary>✅ Determines whether two quaternions are equal.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator ==(
            Quat<T> a,
            Quat<T> b
            )
            => a.Equals(b);

        // ════════════════════════════════════════════════════════════
        /// <summary>✅ Determines whether two quaternions are not equal.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator !=(
            Quat<T> a,
            Quat<T> b
            )
            => !a.Equals(b);

        // ════════════════════════════════════════════════════════════
        // EQUALITY / DIAGNOSTICS
        // ════════════════════════════════════════════════════════════
        /// <summary>✅ Determines whether this quaternion equals another.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(Quat<T> other)
            => X == other.X
            && Y == other.Y
            && Z == other.Z
            && W == other.W;

        // ════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public override bool Equals(
            object? obj
            )
            => obj is Quat<T> other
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
