using System.Numerics;
using System.Runtime.CompilerServices;

using TKingEngine.Mathematics.Albredo.Vector3;
using TKingEngine.Mathematics.Constants;
using TKingEngine.Mathematics.Geometry;
using TKingEngine.Mathematics.Geometry.Frustum;

namespace TKingEngine.Mathematics.Intersections
{
    // ════════════════════════════════════════════════════════════════════════════════
    // RAY
    // ════════════════════════════════════════════════════════════════════════════════
    /// <summary>
    ///     📋 <b>Infinite 3D ray</b> represented in three-dimensional spatial coordinates by a starting origin point and a normalized direction.
    /// </summary>
    /// <typeparam name="T"><i>Numeric floating-point scalar type constrained to .NET generic math interface <see cref="IFloatingPointIeee754{TSelf}"/>.</i></typeparam>
    /// <remarks>
    ///     <para>
    ///         Utilized during screen space mouse picking, line-of-sight checks, physics raycasts, volumetric intersections, and camera frustum construction passes.
    ///     </para>
    ///     <para>
    ///         ⚠️ <b>Predictable Normalization:</b> <see cref="Direction"/> is normalized inside the constructor. This ensures that calculated distance values returned by intersection queries correspond directly to metric world-space lengths and make <see cref="GetPoint"/> behave predictably.
    ///     </para>
    ///     <para>
    ///         ⚠️ <b>Future Intersections:</b> Intersections against dynamic volumes (such as <see cref="Aabb{T}"/> and <see cref="Frustum{T}"/>) are implemented on those target volumes. This type includes forwarding overloads supporting those structures.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="Vec3D{T}"/>
    ///         <seealso cref="Plane{T}"/>
    ///         <seealso cref="Aabb{T}"/>
    ///     </para>
    /// </remarks>
    public readonly struct Ray<T> :
        IEquatable<Ray<T>>
        where T :
        IFloatingPointIeee754<T>
    {
        /// <summary>📦 The Origin - Immutable spatial origin point where the ray begins.</summary>
        public readonly Vec3F<T> Origin;

        /// <summary>📦 The Direction - Immutable unit-length spatial direction vector of the ray.</summary>
        public readonly Vec3F<T> Direction;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="Ray{T}"/> struct, automatically normalizing the input direction vector.
        /// </summary>
        /// <param name="origin">📦 <i>The spatial starting point coordinate of the ray.</i></param>
        /// <param name="direction">🧭 <i>The direction vector of the ray (normalized on initialization).</i></param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Ray(
            Vec3F<T> origin,
            Vec3F<T> direction
            )
        {
            Origin    = origin;

            T lengthSquared = direction.LengthSquared();

            if (lengthSquared <= MathConstants<T>.NormalizationEpsilonSquared)
            {
                throw new ArgumentException(
                    "Ray direction cannot be zero.",
                    nameof(direction));
            }

            Direction = direction.Normalize();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CORE OPERATIONS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔍 Calculates the spatial coordinate point lying at a specified distance along the ray.</summary>
        /// <param name="distance">📦 <i>The scalar distance along the normalized direction.</i></param>
        /// <returns>🔍 <i>The three-dimensional coordinate point result.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec3F<T> GetPoint(T distance)
            => Origin + Direction * distance;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔍 Intersects this ray against a target plane.
        /// </summary>
        /// <remarks>
        ///     🔄 Forwards directly to <see cref="Plane{T}.Raycast"/>.
        /// </remarks>
        /// <param name="plane">📦 <i>The target spatial plane to intersect.</i></param>
        /// <param name="distance">📦 <i>Outputs the calculated travel distance to the plane.</i></param>
        /// <returns>🚩 <i>True if the ray successfully pierces the plane at a non-negative distance; otherwise false.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Intersects(Plane<T> plane, out T distance)
            => plane.Raycast(
                Origin,
                Direction,
                out distance
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔍 Intersects this ray with a sphere defined by a center coordinate point and a scalar radius.
        /// </summary>
        /// <param name="center">📦 <i>The sphere's center coordinate point.</i></param>
        /// <param name="radius">📦 <i>The sphere's scalar radius.</i></param>
        /// <param name="distance">📦 <i>Outputs the calculated travel distance to the nearest intersection point; zero if the ray starts inside.</i></param>
        /// <returns>🚩 <i>True if the ray successfully pierces the sphere in front of the origin; otherwise false.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IntersectsSphere(
            Vec3F<T> center,
            T        radius,
            out T    distance
            )
        {
            if (radius < T.Zero)
            {
                distance = T.Zero;
                return false;
            }

            Vec3F<T> toCenter = center.Sub(Origin);

            // ═══ Project the origin-to-center vector onto the ray direction
            // ═══ to find the closest approach point along the ray.
            T tCenter                     = toCenter.Dot(Direction);
            T distanceSquaredToCenterLine = toCenter.LengthSquared() - tCenter * tCenter;
            T radiusSquared               = radius                   * radius;

            // ═══ Closest point on the (infinite) ray line is already further
            // ═══ from the sphere's axis than the radius — no intersection.
            if (distanceSquaredToCenterLine > radiusSquared + MathConstants<T>.IntersectionEpsilon)
            {
                distance = T.Zero;

                return false;
            }

            T halfChord = T.Sqrt(radiusSquared - distanceSquaredToCenterLine);
            T tEnter    = tCenter - halfChord;
            T tExit     = tCenter + halfChord;

            // Sphere is entirely behind the ray's origin.
            if (tExit < -MathConstants<T>.IntersectionEpsilon)
            {
                distance = T.Zero;

                return false;
            }

            // Ray origin is inside the sphere — nearest intersection is "here".
            distance = tEnter < T.Zero
                     ? T.Zero
                     : tEnter;

            return true;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // OPERATORS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚩 Evaluates component-wise equality between two ray configurations.</summary>
        /// <param name="a">📦 <i>First ray operand.</i></param>
        /// <param name="b">📦 <i>Second ray operand.</i></param>
        /// <returns>🚩 <i>True if both rays have identical origins and direction values; otherwise false.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator
            == (Ray<T> a, Ray<T> b)
            => a.Equals(b);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚩 Evaluates component-wise inequality between two ray configurations.</summary>
        /// <param name="a">📦 <i>First ray operand.</i></param>
        /// <param name="b">📦 <i>Second ray operand.</i></param>
        /// <returns>🚩 <i>True if any origin or direction coordinate differs; otherwise false.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator
            != (Ray<T> a, Ray<T> b)
            => !a.Equals(b);

        // ════════════════════════════════════════════════════════════════════════════════
        // EQUALITY / DIAGNOSTICS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚩 Evaluates equality against another ray of the same numeric component type.</summary>
        /// <param name="other">📦 <i>Target ray instance to compare.</i></param>
        /// <returns>🚩 <i>True if both origin and direction coordinates match; otherwise false.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(Ray<T> other)
            => Origin.Equals(other.Origin)
            && Direction.Equals(other.Direction);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public override bool Equals(object? obj)
            => obj is Ray<T> other
            && Equals(other);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public override int GetHashCode()
            => HashCode.Combine(
                Origin,
                Direction
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public override string ToString()
            => $"Origin: {Origin}, Direction: {Direction}";
    }
}
