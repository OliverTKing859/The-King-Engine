using System.Numerics;
using System.Runtime.CompilerServices;

using TKingEngine.Abstractions.Core.Mathematics;

namespace TKingEngine.Abstractions.Core.Geometry
{
    // ════════════════════════════════════════════════════════════
    // PLANE SIDE
    // ════════════════════════════════════════════════════════════
    /// <summary>🚩 Describes which side of a <see cref="Plane{T}"/> a point lies on.</summary>
    public enum PlaneSide
    {
        /// <summary>🚩 The point lies on the same side as the plane's normal.</summary>
        Front,

        /// <summary>🚩 The point lies on the opposite side from the plane's normal.</summary>
        Back,

        /// <summary>🚩 The point lies on the plane, within a small tolerance.</summary>
        On
    }

    // ════════════════════════════════════════════════════════════
    // PLANE
    // ════════════════════════════════════════════════════════════
    /// <summary>
    ///     📦 Represents an infinite plane in 3D space, defined by the
    ///     equation <c>Normal · P + D = 0</c>.
    /// </summary>
    /// <typeparam name="T">
    ///     The floating-point component type implementing
    ///     <see cref="IFloatingPointIeee754{TSelf}"/>.
    /// </typeparam>
    /// <remarks>
    ///     <para>
    ///         Used for frustum culling (each frustum side is a plane),
    ///         collision/clipping tests, mirrors, and water surfaces.
    ///         This type has zero dependency on any external math
    ///         library.
    ///     </para>
    ///
    ///     <para>
    ///         ⚠️ Most methods here (<see cref="DistanceToPoint"/>,
    ///         <see cref="ClassifyPoint"/>, <see cref="Raycast"/>)
    ///         assume the plane is normalized (<see cref="Normal"/> has
    ///         unit length). Construct via <see cref="FromPoints"/> or
    ///         call <see cref="Normalize"/> to guarantee this — a plane
    ///         built directly from an un-normalized normal will give
    ///         incorrect distances.
    ///     </para>
    ///
    ///     <para>
    ///         ⚠️ There is intentionally no GPU-layout counterpart.
    ///         Planes are a CPU-side culling/collision concept; the few
    ///         cases where shaders need clip planes are typically
    ///         passed as a raw <c>vec4</c> uniform, which
    ///         <see cref="Normal"/>+<see cref="D"/> already maps to
    ///         directly if you need to upload one.
    ///     </para>
    /// </remarks>
    public readonly struct Plane<T> :
        IEquatable<Plane<T>>
        where T :
        IFloatingPointIeee754<T>
    {
        /// <summary>📦 The plane's normal vector.</summary>
        public readonly Vec3D<T> Normal;

        /// <summary>📦 The distance term. For a normalized plane, <c>-D</c> is the signed distance from the origin to the plane along <see cref="Normal"/>.</summary>
        public readonly T D;

        // ════════════════════════════════════════════════════════════
        // CONSTRUTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>🚀 Initializes a new instance of the <see cref="Plane{T}"/> struct from a normal and distance term.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Plane(
            Vec3D<T> normal,
            T d
            )
        {
            Normal = normal;
            D      = d;
        }

        // ════════════════════════════════════════════════════════════
        /// <summary>🚀 Initializes a new instance of the <see cref="Plane{T}"/> struct from a normal and a point known to lie on the plane.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Plane(
            Vec3D<T> normal,
            Vec3D<T> pointOnPlane
            )
        {
            Normal =  normal;
            D      = -normal.Dot(pointOnPlane);
        }

        // ════════════════════════════════════════════════════════════
        // FACTORY METHODS
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🏗️ Creates a normalized plane passing through three
        ///     points, wound counter-clockwise when viewed from the
        ///     side the normal points toward.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Plane<T> FromPoints(
            Vec3D<T> a,
            Vec3D<T> b,
            Vec3D<T> c)
        {
            Vec3D<T> normal = b.Sub(a)
                .Cross(c.Sub(a))
                .Normalize();

            return new Plane<T>(
                normal,
                a
            );
        }

        // ════════════════════════════════════════════════════════════
        // CORE OPERATIONS
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Returns a normalized copy of this plane (unit-length
        ///     normal, <see cref="D"/> scaled to match).
        /// </summary>
        /// <remarks>⚠️ Returns the plane unchanged if <see cref="Normal"/> has zero length, to avoid division-by-zero.</remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Plane<T> Normalize()
        {
            T length = Normal.Length();
            if (length == T.Zero)
                return this;

            return new Plane<T>(
                Normal.Scale(
                    T.One / length),
                    D / length
            );
        }

        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔍 Computes the signed distance from <paramref name="point"/>
        ///     to this plane. Positive if the point is in front (on the
        ///     side the normal points toward), negative if behind.
        /// </summary>
        /// <remarks>⚠️ Assumes this plane is normalized.</remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T DistanceToPoint(
            Vec3D<T> point
            )
            => Normal.Dot(point) + D;

        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔍 Classifies which side of the plane <paramref name="point"/>
        ///     lies on, within <paramref name="epsilon"/> tolerance.
        /// </summary>
        /// <remarks>⚠️ Assumes this plane is normalized.</remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public PlaneSide CassifyPoint(
            Vec3D<T> point,
            T epsilon
            )
        {
            T distance = DistanceToPoint(
                point
            );

            if (distance > epsilon)
                return PlaneSide.Front;

            if (distance < -epsilon)
                return PlaneSide.Back;

            return PlaneSide.On;
        }

        // ════════════════════════════════════════════════════════════
        /// <summary>🔄 Returns a plane with the normal flipped (and <see cref="D"/> negated), representing the same surface facing the opposite direction.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Plane<T> Flip() => new(
            Normal.Negate(),
            -D
        );

        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔍 Intersects a ray (given as <paramref name="origin"/> and
        ///     <paramref name="direction"/>) with this plane.
        /// </summary>
        /// <param name="origin">The ray's starting point.</param>
        /// <param name="direction">The ray's direction. Does not need to be normalized, but <paramref name="distance"/> is only a true world-space distance if it is.</param>
        /// <param name="distance">The distance along the ray to the intersection point, if one exists.</param>
        /// <returns>
        ///     <see langword="true"/> if the ray intersects the plane
        ///     in front of <paramref name="origin"/> (i.e. at a
        ///     non-negative distance); otherwise <see langword="false"/>
        ///     (the ray is parallel to the plane, or the plane is
        ///     behind the ray's origin).
        /// </returns>
        /// <remarks>
        ///     ⚠️ This method exists here (rather than on a future
        ///     <c>Ray</c> type) so <see cref="Plane{T}"/> stays usable
        ///     standalone. Once <c>Ray&lt;T&gt;</c> exists, it will
        ///     likely offer a convenience overload that forwards here.
        /// </remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Raycast(
            Vec3D<T> origin,
            Vec3D<T> direction,
            out T distance
            )
        {
            T denominator = Normal.Dot(
                direction
            );

            if (T.Abs(denominator) < T.Epsilon)
            {
                distance = T.Zero;

                return false;
            }

            distance = -(Normal.Dot(origin) + D) / denominator;

            return distance >= T.Zero;
        }

        // ════════════════════════════════════════════════════════════
        // OPERATORS
        // ════════════════════════════════════════════════════════════
        /// <summary>✅ Determines whether two planes are equal.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator ==(
            Plane<T> a,
            Plane<T> b
            )
            => a.Equals(b);

        // ════════════════════════════════════════════════════════════
        /// <summary>✅ Determines whether two planes are not equal.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator !=(
            Plane<T> a,
            Plane<T> b
            )
            => !a.Equals(b);

        // ════════════════════════════════════════════════════════════
        // EQUALITY / DIAGNOSTICS
        // ════════════════════════════════════════════════════════════
        /// <summary>✅ Determines whether this plane equals another.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(
            Plane<T> other
            )
            => Normal.Equals(other.Normal)
            && D == other.D;

        // ════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public override bool Equals(object? obj)
            => obj is Plane<T> other
            && Equals(other);

        // ════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public override int GetHashCode()
            => HashCode.Combine(
                Normal,
                D
        );

        // ════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public override string ToString()
            => $"Normal: {Normal}, D: {D}";
    }
}
