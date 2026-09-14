using System.Numerics;
using System.Runtime.CompilerServices;

using TKingEngine.Mathematics.Albredo.Vector3;
using TKingEngine.Mathematics.Constants;

namespace TKingEngine.Mathematics.Albredo
{
    // ════════════════════════════════════════════════════════════
    // QUATERNION
    // ════════════════════════════════════════════════════════════
    /// <summary>
    ///     📋 <b>Generic quaternion type</b> used for three-dimensional rotation, orientation, and interpolation.
    /// </summary>
    /// <typeparam name="T">
    ///     Floating-point scalar type constrained to <see cref="IFloatingPointIeee754{TSelf}"/>.
    ///     Use a real floating-point type such as <see cref="float"/> or <see cref="double"/>.
    /// </typeparam>
    /// <remarks>
    ///     <para>
    ///         Quaternions provide stable rotation handling without gimbal lock and are intended for object orientation,
    ///         camera rotation, smooth interpolation, and animation blending.
    ///     </para>
    ///
    ///     <para>
    ///         This type uses only .NET generic math and has no dependency on an external math library.
    ///     </para>
    ///
    ///     <para>
    ///         ⚠️ There is intentionally no GPU-layout counterpart. Quaternion values are expected to be converted into
    ///         matrices before being uploaded to the GPU.
    ///     </para>
    ///
    ///     <para>
    ///         ⚠️ The name collides with <see cref="System.Numerics.Quaternion"/>. When both types are in scope, the
    ///         type name should be qualified to avoid an ambiguous reference.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="Vec3D{T}"/>
    ///     </para>
    /// </remarks>
    public readonly struct Quat<T> :
        IEquatable<Quat<T>> where T :
        IFloatingPointIeee754<T>
    {
        /// <summary>📦 The Quaternion X component.</summary>
        public readonly T X;
        /// <summary>📦 The Quaternion Y component.</summary>
        public readonly T Y;
        /// <summary>📦 The Quaternion Z component.</summary>
        public readonly T Z;
        /// <summary>📦 The Quaternion W component.</summary>
        public readonly T W;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="Quat{T}"/> struct with the specified quaternion components.
        /// </summary>
        /// <param name="x">📦 <i>Initial X component value.</i></param>
        /// <param name="y">📦 <i>Initial Y component value.</i></param>
        /// <param name="z">📦 <i>Initial Z component value.</i></param>
        /// <param name="w">📦 <i>Initial W component value.</i></param>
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
        /// <summary>🚀 Gets the identity quaternion representing no rotation.</summary>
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
        ///     🏗️ Creates a quaternion rotation from an axis and an angle in radians.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         The axis is normalized internally before the quaternion is created.
        ///     </para>
        ///     <para>
        ///         The resulting quaternion represents a rotation around the specified axis by the provided angle.
        ///     </para>
        /// </remarks>
        /// <param name="axis">🧭 <i>The rotation axis.</i></param>
        /// <param name="angleRadians">📦 <i>The rotation angle in radians.</i></param>
        /// <returns>🏗️ <i>A quaternion representing the requested axis-angle rotation.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Quat<T> FromAxisAngle(
            Vec3F<T> axis,
            T        angleRadians
            )
        {
            if (axis.LengthSquared() <= MathConstants<T>.NormalizationEpsilon)
                return Identity;

            Vec3F<T> normalizedAxis = axis.Normalize();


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
        ///     🏗️ Creates a quaternion rotation from yaw, pitch and roll angles in radians.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         The rotation composition order is yaw, then pitch, then roll.
        ///     </para>
        ///     <para>
        ///         Due to quaternion multiplication convention, the implementation
            ///         constructs the final quaternion as: <c>qYaw * qPitch * qRoll</c>.
        ///     </para>
        ///     <para>
        ///         Quaternion multiplication is not commutative, so the order matters.
        ///     </para>
        /// </remarks>
        /// <param name="yawY">📦 <i>Rotation around the Y axis in radians.</i></param>
        /// <param name="pitchX">📦 <i>Rotation around the X axis in radians.</i></param>
        /// <param name="rollZ">📦 <i>Rotation around the Z axis in radians.</i></param>
        /// <returns>🏗️ <i>A quaternion representing the combined Euler rotation.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Quat<T> FromEuler(
            T yawY,
            T pitchX,
            T rollZ
            )
        {
            Quat<T> qYaw   = FromAxisAngle(Vec3F<T>.UnitY, yawY);
            Quat<T> qPitch = FromAxisAngle(Vec3F<T>.UnitX, pitchX);
            Quat<T> qRoll  = FromAxisAngle(Vec3F<T>.UnitZ, rollZ);

            return qYaw * qPitch * qRoll;
        }

        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🏗️ Creates a quaternion that faces the given forward direction using the provided up vector as reference.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         This method assumes a right-handed basis and derives an orthonormal rotation frame from the two direction vectors.
        ///     </para>
        ///     <para>
        ///         The input vectors should define a valid orientation and should not be degenerate.
        ///     </para>
        /// </remarks>
        /// <param name="forward">🧭 <i>The forward direction to face.</i></param>
        /// <param name="up">🧭 <i>The up reference direction.</i></param>
        /// <returns>🏗️ <i>A quaternion representing the requested look rotation.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Quat<T> LookRotation(
            Vec3F<T> forward,
            Vec3F<T> up
            )
        {
            Vec3F<T> f = forward.Normalize();

            Vec3F<T> r = up.Cross(f);

            if (r.LengthSquared() <= MathConstants<T>.NormalizationEpsilon)
            {
                r = Vec3F<T>.UnitX.Cross(f).Normalize();
            }

            r = r.Normalize();

            Vec3F<T> u = f.Cross(r);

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
        /// <summary>🚀 Gets the squared quaternion length without calculating a square root.</summary>
        /// <returns>🚀 <i>The squared magnitude of the quaternion.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T LengthSquared()
            => X * X
             + Y * Y
             + Z * Z
             + W * W;

        // ════════════════════════════════════════════════════════════
        /// <summary>🚀 Gets the quaternion length.</summary>
        /// <returns>🚀 <i>The magnitude of the quaternion.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T Length()
            => T.Sqrt(LengthSquared());

        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚀 Normalizes the quaternion to unit length while preserving its rotational meaning.
        /// </summary>
        /// <remarks>
        ///     Returns <see cref="Identity"/> when the length is zero to avoid division by zero.
        /// </remarks>
        /// <returns>🚀 <i>A unit-length quaternion, or <see cref="Identity"/> if the quaternion has zero length.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Quat<T> Normalize()
        {
            T lengthSquared = LengthSquared();

            if (lengthSquared <= MathConstants<T>.NormalizationEpsilonSquared)
                return Identity;

            T length = T.Sqrt(lengthSquared);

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
        /// <summary>👋 Calculates the dot product between this quaternion and another quaternion.</summary>
        /// <param name="other">📦 <i>The quaternion to compare against.</i></param>
        /// <returns>👋 <i>The scalar dot product value.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T Dot(Quat<T> other)
            => X * other.X
             + Y * other.Y
             + Z * other.Z
             + W * other.W;

        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Gets the conjugate quaternion by negating the vector part and keeping the scalar part unchanged.
        /// </summary>
        /// <remarks>
        ///     For a unit quaternion, the conjugate represents the inverse rotation.
        /// </remarks>
        /// <returns>🔄 <i>The conjugated quaternion.</i></returns>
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
        ///     🔄 Gets the true inverse quaternion.
        /// </summary>
        /// <remarks>
        ///     Unlike <see cref="Conjugate"/>, this method also handles non-unit quaternions correctly.
        /// </remarks>
        /// <returns>🔄 <i>The inverse quaternion.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Quat<T> Inverse()
        {
            T lengthSquared = LengthSquared();

            if (lengthSquared <= MathConstants<T>.NormalizationEpsilon)
                return Identity;

            Quat<T> conjugate = Conjugate();

            return new Quat<T>(
                conjugate.X / lengthSquared,
                conjugate.Y / lengthSquared,
                conjugate.Z / lengthSquared,
                conjugate.W / lengthSquared
            );
        }

        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Composes this quaternion with another quaternion.
        /// </summary>
        /// <remarks>
        ///     The returned rotation applies <paramref name="other"/> first and this quaternion second.
        /// </remarks>
        /// <param name="other">📦 <i>The quaternion to combine with this quaternion.</i></param>
        /// <returns>🔄 <i>The composed rotation quaternion.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Quat<T> Multiply(Quat<T> other)
            => new(
            W * other.X + X * other.W + Y * other.Z - Z * other.Y,
            W * other.Y - X * other.Z + Y * other.W + Z * other.X,
            W * other.Z + X * other.Y - Y * other.X + Z * other.W,
            W * other.W - X * other.X - Y * other.Y - Z * other.Z
        );

        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Rotates a vector by this quaternion.
        /// </summary>
        /// <remarks>
        ///     The rotation uses the optimized vector form instead of constructing a temporary quaternion.
        /// </remarks>
        /// <param name="vector">🧭 <i>The vector to rotate.</i></param>
        /// <returns>🔄 <i>The rotated vector.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec3F<T> RotateVector(Vec3F<T> vector)
        {
            Vec3F<T> qAxis = new(
                X,
                Y,
                Z
            );

            T two = T.One + T.One;

            Vec3F<T> t = qAxis.Cross(vector) * two;

            return vector + (t * W) + qAxis.Cross(t);
        }

        // ════════════════════════════════════════════════════════════
        // INTERPOLATION
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Linearly interpolates between two quaternions and normalizes the result.
        /// </summary>
        /// <remarks>
        ///     This is a normalized linear interpolation variant and is cheaper than spherical interpolation.
        /// </remarks>
        /// <param name="a">📦 <i>The starting quaternion.</i></param>
        /// <param name="b">📦 <i>The ending quaternion.</i></param>
        /// <param name="t">📦 <i>The interpolation factor in the range from 0 to 1.</i></param>
        /// <returns>🔄 <i>The interpolated quaternion.</i></returns>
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
        ///     🔄 Spherically interpolates between two quaternions.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         This interpolation preserves constant angular velocity and is intended for smooth rotation transitions.
        ///     </para>
        ///     <para>
        ///         When the quaternions are almost identical, the method falls back to linear interpolation to avoid numerical instability.
        ///     </para>
        /// </remarks>
        /// <param name="a">📦 <i>The starting quaternion.</i></param>
        /// <param name="b">📦 <i>The ending quaternion.</i></param>
        /// <param name="t">📦 <i>The interpolation factor in the range from 0 to 1.</i></param>
        /// <returns>🔄 <i>The spherically interpolated quaternion.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Quat<T> Slerp(
            Quat<T> a,
            Quat<T> b,
            T       t
            )
        {
            a = a.Normalize();
            b = b.Normalize();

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
            ).Normalize();
        }

        // ════════════════════════════════════════════════════════════
        // OPERATORS
        // ════════════════════════════════════════════════════════════
        /// <summary>🔄 Composes two rotations.</summary>
        /// <param name="a">📦 <i>The first quaternion operand.</i></param>
        /// <param name="b">📦 <i>The second quaternion operand.</i></param>
        /// <returns>🔄 <i>The composed quaternion result.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Quat<T> operator
            *  (Quat<T> a, Quat<T> b)
            => a.Multiply(b);

        // ════════════════════════════════════════════════════════════
        /// <summary>🔄 Rotates a vector by a quaternion.</summary>
        /// <param name="q">📦 <i>The quaternion used for rotation.</i></param>
        /// <param name="v">🧭 <i>The vector to rotate.</i></param>
        /// <returns>🔄 <i>The rotated vector result.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec3F<T> operator
            *  (Quat<T> q, Vec3F<T> v)
            => q.RotateVector(v);

        // ════════════════════════════════════════════════════════════
        /// <summary>✅ Determines whether two quaternions are equal.</summary>
        /// <param name="a">📦 <i>The first quaternion to compare.</i></param>
        /// <param name="b">📦 <i>The second quaternion to compare.</i></param>
        /// <returns>✅ <i>True if all four components are equal; otherwise false.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator
            == (Quat<T> a, Quat<T> b)
            => a.Equals(b);

        // ════════════════════════════════════════════════════════════
        /// <summary>✅ Determines whether two quaternions are not equal.</summary>
        /// <param name="a">📦 <i>The first quaternion to compare.</i></param>
        /// <param name="b">📦 <i>The second quaternion to compare.</i></param>
        /// <returns>✅ <i>True if at least one component differs; otherwise false.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator
            != (Quat<T> a, Quat<T> b)
            => !a.Equals(b);

        // ════════════════════════════════════════════════════════════
        // EQUALITY / DIAGNOSTICS
        // ════════════════════════════════════════════════════════════
        /// <summary>✅ Determines whether this quaternion equals another quaternion.</summary>
        /// <param name="other">📦 <i>The quaternion to compare against.</i></param>
        /// <returns>✅ <i>True if all components are equal; otherwise false.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(Quat<T> other)
            => X == other.X
            && Y == other.Y
            && Z == other.Z
            && W == other.W;

        // ════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public override bool Equals(object? obj)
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
