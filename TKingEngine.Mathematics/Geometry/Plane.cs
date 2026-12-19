using System.Numerics;
using System.Runtime.CompilerServices;

using TKingEngine.Mathematics.Albredo.Vector3;
using TKingEngine.Mathematics.Constants;
using TKingEngine.Mathematics.Geometry.Frustum;

namespace TKingEngine.Mathematics.Geometry
{
    // ════════════════════════════════════════════════════════════════════════════════
    // PLANE SIDE
    // ════════════════════════════════════════════════════════════════════════════════
    /// <summary>🚩 Describes which orientation side of a spatial <see cref="Plane{T}"/> a given coordinate point lies on.</summary>
    public enum PlaneSide
    {
        /// <summary>🚩 The point lies on the same side as the plane's normal.</summary>
        Front,

        /// <summary>🚩 The point lies on the opposite side from the plane's normal.</summary>
        Back,

        /// <summary>🚩 The point lies on the plane, within a small tolerance.</summary>
        On
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // PLANE
    // ════════════════════════════════════════════════════════════════════════════════
    /// <summary>
    ///     📋 <b>Infinite 3D plane</b> defined mathematically by the standard plane equation <c>Normal · P + D = 0</c>.
    /// </summary>
    /// <typeparam name="T"><i>Numeric floating-point scalar type constrained to .NET generic math interface <see cref="IFloatingPointIeee754{TSelf}"/>.</i></typeparam>
    /// <remarks>
    ///     <para>
    ///         Utilized during camera frustum extraction, collision boundary queries, clipping passes, planar reflection mirroring, and water surface physics.
    ///     </para>
    ///     <para>
    ///         ⚠️ <b>Normalization Requirement:</b> Most trigonometric/geometric queries (e.g., <see cref="DistanceToPoint"/>, <see cref="ClassifyPoint"/>, <see cref="Raycast"/>) assume the plane's normal is normalized. Construct via <see cref="FromPoints"/> or call <see cref="Normalize"/> explicitly to guarantee predictable distance measurements.
    ///     </para>
    ///     <para>
    ///         ⚠️ <b>No GPU Counterpart:</b> This structure is designed as a CPU-side culling and math helper. For shader-level clipping planes, passing normal vectors and distances as sequential <c>vec4</c> parameters is recommended.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="Vec3D{T}"/>
    ///         <seealso cref="Frustum{T}"/>
    ///     </para>
    /// </remarks>
    public readonly struct Plane<T> :
        IEquatable<Plane<T>> where T :
        IFloatingPointIeee754<T>
    {
        /// <summary>📦 The Normal - Immutable normalized perpendicular vector of the plane.</summary>
        public readonly Vec3F<T> Normal;

        /// <summary>📦 The Distance Term - Immutable scalar offset; for a normalized plane, <c>-D</c> defines the signed distance from origin coordinates along the normal vector.</summary>
        public readonly T        D;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="Plane{T}"/> struct from a normal vector and a scalar distance.
        /// </summary>
        /// <param name="normal">📦 <i>The perpendicular normal vector of the plane.</i></param>
        /// <param name="d">📦 <i>The scalar distance offset constant.</i></param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Plane(
            Vec3F<T> normal,
            T        d
            )
        {
            T length = normal.Length();

            if (length <= MathConstants<T>.NormalizationEpsilon)
            {
                Normal = Vec3F<T>.Zero;
                D      = T.Zero;
                return;
            }

            T inverseLength = T.One / length;

            Normal = normal * inverseLength;
            D      = d      * inverseLength;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="Plane{T}"/> struct from a normal vector and a coordinate point on the plane.
        /// </summary>
        /// <param name="normal">📦 <i>The perpendicular normal vector of the plane.</i></param>
        /// <param name="pointOnPlane">📦 <i>A coordinate point lying exactly on the plane's surface.</i></param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Plane(
            Vec3F<T> normal,
            Vec3F<T> pointOnPlane
            )
        {
            Normal =  normal;
            D      = -normal.Dot(pointOnPlane);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // FACTORY METHODS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🏗️ Creates a normalized spatial plane from three coordinate points, wound counter-clockwise.
        /// </summary>
        /// <param name="a">📦 <i>First coordinates point defining the plane.</i></param>
        /// <param name="b">📦 <i>Second coordinates point defining the plane.</i></param>
        /// <param name="c">📦 <i>Third coordinates point defining the plane.</i></param>
        /// <returns>🏗️ <i>A new normalized spatial plane instance.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Plane<T> FromPoints(
            Vec3F<T> a,
            Vec3F<T> b,
            Vec3F<T> c
            )
        {
            Vec3F<T> cross = b.Sub(a).Cross(c.Sub(a));

            if (cross.LengthSquared() <= MathConstants<T>.NormalizationEpsilonSquared)
                throw new ArgumentException(
                    "The three points must not be collinear.");

            Vec3F<T> normal = cross.Normalize();

            return new Plane<T>(
                normal,
                a
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CORE OPERATIONS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Calculates a normalized copy of this plane with a unit-length normal and appropriately scaled distance offset.
        /// </summary>
        /// <remarks>
        ///     ⚠️ Returns the current plane as-is if the normal vector is zero to prevent division-by-zero errors.
        /// </remarks>
        /// <returns>🔄 <i>The normalized plane copy.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Plane<T> Normalize()
        {
            T lengthSquared = Normal.LengthSquared();

            if (lengthSquared <= MathConstants<T>.NormalizationEpsilonSquared)
                return this;

            T inverseLength = T.One / T.Sqrt(lengthSquared);

            return new Plane<T>(
                Normal * inverseLength,
                D * inverseLength
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔍 Calculates the signed distance from a given spatial coordinate point to this plane.
        /// </summary>
        /// <remarks>
        ///     ⚠️ This calculation assumes that this plane is already normalized.
        /// </remarks>
        /// <param name="point">📦 <i>Target position coordinate point to evaluate.</i></param>
        /// <returns>🔍 <i>A positive distance scalar value if in front; otherwise a negative scalar if behind.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T DistanceToPoint(Vec3F<T> point)
            => Normal.Dot(point) + D;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔍 Evaluates which orientation side of this plane a specified coordinate point resides on, within a given tolerance.
        /// </summary>
        /// <remarks>
        ///     ⚠️ This classification assumes that this plane is already normalized.
        /// </remarks>
        /// <param name="point">📦 <i>Target position coordinate point to test.</i></param>
        /// <param name="epsilon">📦 <i>Tolerance scalar margin.</i></param>
        /// <returns>🚩 <i>The plane classification side of the tested coordinate.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public PlaneSide ClassifyPoint(
            Vec3F<T> point,
            T        epsilon
            )
        {
            T distance = DistanceToPoint(point);

            if (distance >  epsilon)
                return PlaneSide.Front;

            if (distance < -epsilon)
                return PlaneSide.Back;

            return PlaneSide.On;
        }
        
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔍 Evaluates which orientation side of this plane a specified coordinate point resides on, within a given tolerance.
        /// </summary>
        /// <remarks>
        ///     ⚠️ This classification assumes that this plane is already normalized.
        /// </remarks>
        /// <param name="point">📦 <i>Target position coordinate point to test.</i></param>
        /// <param name="epsilon">📦 <i>Tolerance scalar margin.</i></param>
        /// <returns>🚩 <i>The plane classification side of the tested coordinate.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public PlaneSide ClassifyPoint(Vec3F<T> point)
        {
            return ClassifyPoint(
                point,
                MathConstants<T>.GeometryEpsilon
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔄 Flips the plane's normal direction and negates the distance offset, producing a plane pointing in the opposite direction.</summary>
        /// <returns>🔄 <i>The reversed facing plane instance.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Plane<T> Flip()
            => new(
                Normal.Negate(),
                -D
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔍 Intersects a spatial ray against this plane.
        /// </summary>
        /// <param name="origin">📦 <i>The ray's starting position coordinate point.</i></param>
        /// <param name="direction">🧭 <i>The directional path vector of the target ray. Does not need to be normalized, but physical distance results assume normal ray paths.</i></param>
        /// <param name="distance">📦 <i>Outputs the calculated travel distance along the ray to the intersection point.</i></param>
        /// <returns>🚩 <i>True if the ray pierces the plane at a non-negative distance; otherwise false (meaning the ray is parallel or the plane is behind the origin).</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Raycast(
            Vec3F<T> origin,
            Vec3F<T> direction,
            out T    distance
            )
        {
            T denominator =Normal.Dot(direction);

            if (T.Abs(denominator) < MathConstants<T>.IntersectionEpsilon)
            {
                distance = T.Zero;

                return false;
            }

            distance = -(Normal.Dot(origin) + D) / denominator;

            return distance >= T.Zero;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // OPERATORS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚩 Evaluates component-wise equality between two plane configurations.</summary>
        /// <param name="a">📦 <i>First plane operand.</i></param>
        /// <param name="b">📦 <i>Second plane operand.</i></param>
        /// <returns>🚩 <i>True if both normals and distances match; otherwise false.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator
            == (Plane<T> a, Plane<T> b)
            => a.Equals(b);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚩 Evaluates component-wise inequality between two plane configurations.</summary>
        /// <param name="a">📦 <i>First plane operand.</i></param>
        /// <param name="b">📦 <i>Second plane operand.</i></param>
        /// <returns>🚩 <i>True if any corresponding properties differ; otherwise false.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator
            != (Plane<T> a, Plane<T> b)
            => !a.Equals(b);

        // ════════════════════════════════════════════════════════════════════════════════
        // EQUALITY / DIAGNOSTICS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚩 Evaluates equality against another plane of the same numeric component type.</summary>
        /// <param name="other">📦 <i>Target plane instance to compare.</i></param>
        /// <returns>🚩 <i>True if the normal and distance match; otherwise false.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(Plane<T> other)
            => Normal.Equals(other.Normal)
            && T.Abs(D - other.D) <= MathConstants<T>.Epsilon;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public override bool Equals(object? obj)
            => obj is Plane<T> other
            && Equals(other);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public override int GetHashCode()
            => HashCode.Combine(
                Normal,
                D
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public override string ToString()
            => $"Normal: {Normal}, D: {D}";
    }
}
