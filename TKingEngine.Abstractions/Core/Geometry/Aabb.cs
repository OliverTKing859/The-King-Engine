using System.Numerics;
using System.Runtime.CompilerServices;
using TKingEngine.Abstractions.Core.Mathematics;

namespace TKingEngine.Abstractions.Core.Geometry
{
    // ════════════════════════════════════════════════════════════
    // AXIS-ALIGNED BOUNDING BOX
    // ════════════════════════════════════════════════════════════
    /// <summary>
    ///     📦 Represents an axis-aligned bounding box (AABB) in 3D
    ///     space, defined by its minimum and maximum corners.
    /// </summary>
    /// <typeparam name="T">
    ///     The floating-point component type implementing
    ///     <see cref="IFloatingPointIeee754{TSelf}"/>.
    /// </typeparam>
    /// <remarks>
    ///     <para>
    ///         Used for broad-phase collision detection, frustum
    ///         culling, spatial partitioning (octrees/BVH), and quick
    ///         ray-object rejection tests before falling back to
    ///         precise mesh intersection. This type has zero
    ///         dependency on any external math library.
    ///     </para>
    ///
    ///     <para>
    ///         ⚠️ This struct does not validate that <see cref="Min"/>
    ///         is component-wise less than or equal to <see cref="Max"/>.
    ///         An inverted box (built e.g. by starting from
    ///         <see cref="Empty"/> and never expanding it) will behave
    ///         as if it contains nothing, which is the expected
    ///         "empty accumulator" starting state for
    ///         <see cref="Expand(Vec3D{T})"/>/<see cref="Union"/> loops.
    ///     </para>
    /// </remarks>
    public readonly struct Aabb<T> :
        IEquatable<Aabb<T>>
        where T :
        IFloatingPointIeee754<T>,
        IMinMaxValue<T>
    {
        /// <summary>📦 The box's minimum corner.</summary>
        public readonly Vec3D<T> Min;

        /// <summary>📦 The box's maximum corner.</summary>
        public readonly Vec3D<T> Max;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>🚀 Initializes a new instance of the <see cref="Aabb{T}"/> struct.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Aabb(
            Vec3D<T> min,
            Vec3D<T> max
            )
        {
            Min = min;
            Max = max;
        }

        // ════════════════════════════════════════════════════════════
        // STATIC CONSTANTS
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚀 An inverted "empty" box, useful as the starting
        ///     accumulator for a loop of <see cref="Expand(Vec3D{T})"/>
        ///     calls — the first expansion snaps both corners to the
        ///     first point.
        /// </summary>
        public static Aabb<T> Empty
            => new(
                new Vec3D<T>(
                    T.MaxValue,
                    T.MaxValue,
                    T.MaxValue
                    ),
                new Vec3D<T>(
                    T.MinValue,
                    T.MinValue,
                    T.MinValue
                    )
        );

        // ════════════════════════════════════════════════════════════
        // FACTORY METHODS
        // ════════════════════════════════════════════════════════════
        /// <summary>🏗️ Creates the smallest box containing all of <paramref name="points"/>.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Aabb<T> FromPoints(
            ReadOnlySpan<Vec3D<T>> points
            )
        {
            Aabb<T> result = Empty;

            for (int i = 0; i < points.Length; i++)
            {
                result = result.Expand(points[i]);
            }

            return result;
        }

        // ════════════════════════════════════════════════════════════
        /// <summary>🏗️ Creates a box from a center point and half-extents in each axis.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Aabb<T> FromCenterExtents(
            Vec3D<T> center,
            Vec3D<T> extents
            )
            => new(
                center.Sub(extents),
                center.Add(extents)
        );

        // ════════════════════════════════════════════════════════════
        // DERIVED PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>📄 Gets the center point of the box.</summary>
        public Vec3D<T> Center
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                T two = T.One + T.One;
                return new Vec3D<T>(
                    (Min.X + Max.X) / two,
                    (Min.Y + Max.Y) / two,
                    (Min.Z + Max.Z) / two
                );
            }
        }

        // ════════════════════════════════════════════════════════════
        /// <summary>📄 Gets the full size of the box along each axis (<see cref="Max"/> − <see cref="Min"/>).</summary>
        public Vec3D<T> Size
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Max.Sub(Min);
        }

        // ════════════════════════════════════════════════════════════
        /// <summary>📄 Gets the half-size of the box along each axis.</summary>
        public Vec3D<T> Extents
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                T two = T.One + T.One;
                Vec3D<T> size = Size;

                return new Vec3D<T>(
                    size.X / two,
                    size.Y / two,
                    size.Z / two
                );
            }
        }

        // ════════════════════════════════════════════════════════════
        // CORE OPERATIONS
        // ════════════════════════════════════════════════════════════
        /// <summary>🔍 Determines whether <paramref name="point"/> lies within (or on the surface of) this box.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Contains(Vec3D<T> point)
            => point.X >= Min.X && point.X <= Max.X
            && point.Y >= Min.Y && point.Y <= Max.Y
            && point.Z >= Min.Z && point.Z <= Max.Z;

        // ════════════════════════════════════════════════════════════
        /// <summary>🔍 Determines whether <paramref name="other"/> overlaps this box.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Intersects(Aabb<T> other)
            => Min.X <= other.Max.X && Max.X >= other.Min.X
            && Min.Y <= other.Max.Y && Max.Y >= other.Min.Y
            && Min.Z <= other.Max.Z && Max.Z >= other.Min.Z;

        // ════════════════════════════════════════════════════════════
        /// <summary>🔄 Returns the smallest box containing both this box and <paramref name="other"/>.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Aabb<T> Union(Aabb<T> other)
            => new(
                Vec3D<T>.Min(Min, other.Min),
                Vec3D<T>.Max(Max, other.Max)
        );

        // ════════════════════════════════════════════════════════════
        /// <summary>🔄 Returns the smallest box containing this box and <paramref name="point"/>.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Aabb<T> Expand(
            Vec3D<T> point)
            => new(
                Vec3D<T>.Min(Min, point),
                Vec3D<T>.Max(Max, point)
        );

        // ════════════════════════════════════════════════════════════
        /// <summary>🔄 Returns a box grown outward by <paramref name="amount"/> on every side.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Aabb<T> Grow(T amount)
        {
            Vec3D<T> delta = new(
                amount,
                amount,
                amount
            );

            return new Aabb<T>(
                Min.Sub(delta),
                Max.Add(delta)
            );
        }

        // ════════════════════════════════════════════════════════════
        /// <summary>🔍 Returns the closest point on or inside this box to <paramref name="point"/>.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec3D<T> ClosestPoint(
            Vec3D<T> point)
            => point.Clamp(
                Min,
                Max
        );

        // ════════════════════════════════════════════════════════════
        /// <summary>🔍 Computes the squared distance from <paramref name="point"/> to this box (zero if <paramref name="point"/> is inside).</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T DistanceSquared(Vec3D<T> point)
            => ClosestPoint(point).DistanceSquared(point);

        // ════════════════════════════════════════════════════════════
        /// <summary>🔍 Computes the distance from <paramref name="point"/> to this box (zero if <paramref name="point"/> is inside).</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T Distance(Vec3D<T> point)
            => ClosestPoint(point).Distance(point);

        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔍 Intersects a ray (given as <paramref name="origin"/> and
        ///     <paramref name="direction"/>) with this box using the
        ///     slab method.
        /// </summary>
        /// <param name="origin">The ray's starting point.</param>
        /// <param name="direction">The ray's direction. Should be unit-length for <paramref name="distance"/> to be a true world-space distance.</param>
        /// <param name="distance">The distance along the ray to the entry point. If the ray starts inside the box, this is <c>0</c>.</param>
        /// <returns><see langword="true"/> if the ray intersects the box in front of <paramref name="origin"/>.</returns>
        /// <remarks>
        ///     ⚠️ This method exists here (rather than on
        ///     <see cref="Ray{T}"/>) to mirror the pattern established
        ///     by <see cref="Plane{T}.Raycast"/>. Add a convenience
        ///     <c>Ray&lt;T&gt;.IntersectsAabb</c> overload that forwards
        ///     here if you want the call site to read
        ///     <c>ray.IntersectsAabb(box, out d)</c> instead.
        /// </remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Raycast(
            Vec3D<T> origin,
            Vec3D<T> direction,
            out T distance
            )
        {
            T tMin = T.Zero;
            T tMax = T.CreateChecked(double.PositiveInfinity);

            if (!SlabIntersect(origin.X, direction.X, Min.X, Max.X, ref tMin, ref tMax) ||
                !SlabIntersect(origin.Y, direction.Y, Min.Y, Max.Y, ref tMin, ref tMax) ||
                !SlabIntersect(origin.Z, direction.Z, Min.Z, Max.Z, ref tMin, ref tMax))
            {
                distance = T.Zero;
                return false;
            }

            distance = tMin;

            return true;
        }

        // ════════════════════════════════════════════════════════════
        /// <summary>⚙️ Narrows the [tMin, tMax] intersection interval against a single axis's slab. Returns false if the interval becomes empty.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static bool SlabIntersect(
            T origin,
            T direction,
            T slabMin,
            T slabMax,
            ref T tMin,
            ref T tMax)
        {
            if (T.Abs(direction) < T.Epsilon)
            {
                // ═══ Ray is parallel to this axis's slab — only valid if
                // ═══ the origin already lies within it.
                return origin >= slabMin && origin <= slabMax;
            }

            T invDirection = T.One / direction;
            T t1 = (slabMin - origin) * invDirection;
            T t2 = (slabMax - origin) * invDirection;

            if (t1 > t2) (t1, t2) = (t2, t1);

            tMin = T.Max(tMin, t1);
            tMax = T.Min(tMax, t2);

            return tMin <= tMax;
        }

        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Returns the smallest AABB that contains this box after
        ///     being transformed by <paramref name="matrix"/>.
        /// </summary>
        /// <remarks>
        ///     🚀 Uses Arvo's method (transforming center/extents via
        ///     the matrix's absolute row values) instead of transforming
        ///     all 8 corners and re-deriving min/max — mathematically
        ///     equivalent, but cheaper.
        /// </remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Aabb<T> TransformedBy(Mat4x4<T> matrix)
        {
            Vec3D<T> center  = Center;
            Vec3D<T> extends = Extents;

            Vec3D<T> newCenter = matrix.TransformPoint(center);

            T newExtendsX =
                T.Abs(extends.X * matrix.M11) +
                T.Abs(extends.Y * matrix.M21) +
                T.Abs(extends.Z * matrix.M31);
            T newExtendsY =
                T.Abs(extends.X * matrix.M12) +
                T.Abs(extends.Y * matrix.M22) +
                T.Abs(extends.Z * matrix.M32);
            T newExtendsZ = 
                T.Abs(extends.X * matrix.M13) +
                T.Abs(extends.Y * matrix.M23) +
                T.Abs(extends.Z * matrix.M33);

            Vec3D<T> newExtents = new(
                newExtendsX,
                newExtendsY,
                newExtendsZ
            );

            return FromCenterExtents(
                newCenter,
                newExtents
            );
        }

        // ════════════════════════════════════════════════════════════
        // OPERATORS
        // ════════════════════════════════════════════════════════════
        /// <summary>✅ Determines whether two boxes are equal.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator ==(
            Aabb<T> a,
            Aabb<T> b)
            => a.Equals(b);

        // ════════════════════════════════════════════════════════════
        /// <summary>✅ Determines whether two boxes are not equal.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator !=(
            Aabb<T> a,
            Aabb<T> b)
            => !a.Equals(b);

        // ════════════════════════════════════════════════════════════
        // EQUALITY / DIAGNOSTICS
        // ════════════════════════════════════════════════════════════
        /// <summary>✅ Determines whether this box equals another.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(Aabb<T> other)
            => Min.Equals(other.Min)
            && Max.Equals(other.Max);

        /// <inheritdoc/>
        public override bool Equals(object? obj)
            => obj is Aabb<T> other
            && Equals(other);

        /// <inheritdoc/>
        public override int GetHashCode()
            => HashCode.Combine(
                Min,
                Max
        );

        /// <inheritdoc/>
        public override string ToString()
            => $"Min: {Min}, Max: {Max}";
    }
}
