using System.Numerics;
using System.Runtime.CompilerServices;

using TKingEngine.Abstractions.Core.Mathematics;

namespace TKingEngine.Abstractions.Core.Geometry
{
    // ════════════════════════════════════════════════════════════
    // RAY
    // ════════════════════════════════════════════════════════════
    /// <summary>
    ///     📦 Represents a ray in 3D space: an origin point and a
    ///     direction extending infinitely.
    /// </summary>
    /// <typeparam name="T">
    ///     The floating-point component type implementing
    ///     <see cref="IFloatingPointIeee754{TSelf}"/>.
    /// </typeparam>
    /// <remarks>
    ///     <para>
    ///         Used for mouse picking, line-of-sight checks, physics
    ///         raycasts, and camera frustum construction. This type has
    ///         zero dependency on any external math library.
    ///     </para>
    ///
    ///     <para>
    ///         ⚠️ <see cref="Direction"/> is normalized in the
    ///         constructor. This means the <c>distance</c>/<c>t</c>
    ///         values returned by intersection methods are true
    ///         world-space distances along the ray, and
    ///         <see cref="GetPoint"/> behaves predictably. If you
    ///         instead kept an un-normalized direction (as some engines
    ///         do, to carry a "max distance" in the direction's
    ///         length), <c>t</c> would be a fraction of that length
    ///         instead — a common source of confusion, which is why
    ///         this type normalizes up front rather than leaving it to
    ///         the caller.
    ///     </para>
    ///
    ///     <para>
    ///         ⚠️ Intersection tests against boxes and frustums are not
    ///         included here yet — they will be added once
    ///         <c>Aabb&lt;T&gt;</c>/<c>Frustum&lt;T&gt;</c> exist, most
    ///         likely as convenience overloads on this type that
    ///         forward to those types (mirroring how
    ///         <see cref="Intersects(Plane{T}, out T)"/> forwards to
    ///         <see cref="Plane{T}.Raycast"/>).
    ///     </para>
    /// </remarks>
    public readonly struct Ray<T> :
        IEquatable<Ray<T>>
        where T :
        IFloatingPointIeee754<T>
    {
        /// <summary>📦 The ray's starting point.</summary>
        public readonly Vec3D<T> Origin;

        /// <summary>📦 The ray's direction. Always unit-length (see remarks on the type).</summary>
        public readonly Vec3D<T> Direction;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>🚀 Initializes a new instance of the <see cref="Ray{T}"/> struct, normalizing <paramref name="direction"/>.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Ray(
            Vec3D<T> origin,
            Vec3D<T> direction
            )
        {
            Origin    = origin;
            Direction = direction.Normalize();
        }

        // ════════════════════════════════════════════════════════════
        // CORE OPERATIONS
        // ════════════════════════════════════════════════════════════
        /// <summary>🔍 Returns the point at <paramref name="distance"/> along the ray from <see cref="Origin"/>.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec3D<T> GetPoint(T distance)
            => Origin + Direction * distance;

        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔍 Intersects this ray with <paramref name="plane"/>.
        /// </summary>
        /// <remarks>🔄 Forwards to <see cref="Plane{T}.Raycast"/> — see that method for the assumptions involved.</remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Intersects(
            Plane<T> plane, out T distance)
            => plane.Raycast(
                Origin,
                Direction,
                out distance
        );

        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔍 Intersects this ray with a sphere defined by
        ///     <paramref name="center"/> and <paramref name="radius"/>.
        /// </summary>
        /// <param name="center">The sphere's center.</param>
        /// <param name="radius">The sphere's radius.</param>
        /// <param name="distance">
        ///     The distance along the ray to the nearest intersection
        ///     point, if one exists. If the ray starts inside the
        ///     sphere, this is <c>0</c>.
        /// </param>
        /// <returns><see langword="true"/> if the ray intersects the sphere in front of <see cref="Origin"/>.</returns>
        /// <remarks>
        ///     ⚠️ Takes a raw <paramref name="center"/>/<paramref name="radius"/>
        ///     pair rather than a <c>BoundingSphere</c> type, since that
        ///     type does not exist yet. Once it does, it will likely
        ///     offer a convenience overload that forwards here.
        /// </remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IntersectsSphere(
            Vec3D<T> center,
            T        radius,
            out T    distance
            )
        {
            Vec3D<T> toCenter = center.Sub(
                Origin
            );

            T two = T.One + T.One;

            // ═══ Project the origin-to-center vector onto the ray direction
            // ═══ to find the closest approach point along the ray.
            T tCenter                     = toCenter.Dot(Direction);
            T distanceSquaredToCenterLine = toCenter.LengthSquared() - tCenter * tCenter;
            T radiusSquared               = radius                   * radius;

            // ═══ Closest point on the (infinite) ray line is already further
            // ═══ from the sphere's axis than the radius — no intersection.
            if (distanceSquaredToCenterLine > radiusSquared)
            {
                distance = T.Zero;

                return false;
            }

            T halfChord = T.Sqrt(radiusSquared - distanceSquaredToCenterLine);
            T tEnter    = tCenter - halfChord;
            T tExit     = tCenter + halfChord;

            // Sphere is entirely behind the ray's origin.
            if (tExit < T.Zero)
            {
                distance = T.Zero;

                return false;
            }

            // Ray origin is inside the sphere — nearest intersection is "here".
            distance = tEnter < T.Zero ? T.Zero : tEnter;

            return true;
        }

        // ════════════════════════════════════════════════════════════
        // OPERATORS
        // ════════════════════════════════════════════════════════════
        /// <summary>✅ Determines whether two rays are equal.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator ==(
            Ray<T> a,
            Ray<T> b)
            =>
            a.Equals(b);

        // ════════════════════════════════════════════════════════════
        /// <summary>✅ Determines whether two rays are not equal.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator !=(
            Ray<T> a,
            Ray<T> b)
            => !a.Equals(b);

        // ════════════════════════════════════════════════════════════
        // EQUALITY / DIAGNOSTICS
        // ════════════════════════════════════════════════════════════
        /// <summary>✅ Determines whether this ray equals another.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(
            Ray<T> other)
            => Origin.Equals(other.Origin)
            && Direction.Equals(other.Direction);

        // ════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public override bool Equals(object? obj)
            => obj is Ray<T> other
            && Equals(other);

        // ════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public override int GetHashCode()
            => HashCode.Combine(
                Origin,
                Direction
        );

        // ════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public override string ToString()
            => $"Origin: {Origin}, Direction: {Direction}";
    }
}
