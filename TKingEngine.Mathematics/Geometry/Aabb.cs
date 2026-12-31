using System.Numerics;
using System.Runtime.CompilerServices;

using TKingEngine.Mathematics.Albredo;
using TKingEngine.Mathematics.Albredo.Vector3;
using TKingEngine.Mathematics.Constants;

namespace TKingEngine.Mathematics.Geometry
{
    // ════════════════════════════════════════════════════════════════════════════════
    // AXIS-ALIGNED BOUNDING BOX
    // ════════════════════════════════════════════════════════════════════════════════
    /// <summary>
    ///     📋 <b>Axis-aligned bounding box (AABB)</b> represented in three-dimensional spatial coordinates by its minimum and maximum extreme corners.
    /// </summary>
    /// <typeparam name="T"><i>Numeric floating-point scalar type constrained to .NET generic math interfaces <see cref="IFloatingPointIeee754{TSelf}"/> and <see cref="IMinMaxValue{T}"/>.</i></typeparam>
    /// <remarks>
    ///     <para>
    ///         Utilized during broad-phase collision queries, viewport frustum culling, hierarchical spatial acceleration structures (octrees/BVH), and rapid raycast intersection pre-filtering.
    ///     </para>
    ///     <para>
    ///         ⚠️ <b>Corner Relationship Validation:</b> This structure does not explicitly validate that <see cref="Min"/> components reside component-wise strictly below <see cref="Max"/> bounds.
    ///         An inverted bounding box (often initialized starting via <see cref="Empty"/> and expanding inside a loop) functions as a mathematical empty accumulator, naturally snapping to initial coordinates upon calling <see cref="Expand(Vec3D{T})"/> or <see cref="Union"/>.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="Vec3D{T}"/>
    ///         <seealso cref="Mat4x4{T}"/>
    ///     </para>
    /// </remarks>
    public readonly struct Aabb<T> :
        IEquatable<Aabb<T>> where T :
        IFloatingPointIeee754<T>,
        IMinMaxValue<T>
    {
        /// <summary>📦 The Minimum Corner - Immutable lower coordinate boundaries of the bounding box.</summary>
        public readonly Vec3F<T> Min;

        /// <summary>📦 The Maximum Corner - Immutable upper coordinate boundaries of the bounding box.</summary>
        public readonly Vec3F<T> Max;

        // ════════════════════════════════════════════════════════════════════════════════
        // STATIC CONSTANTS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚀 Gets an inverted empty bounding box instance acting as a mathematical starting accumulator for coordinate consolidation loops.</summary>
        public static Aabb<T> Empty
            => new(
                new Vec3F<T>(
                    T.MaxValue,
                    T.MaxValue,
                    T.MaxValue
                    ),

                new Vec3F<T>(
                    T.MinValue,
                    T.MinValue,
                    T.MinValue
                    )
                );

        // ════════════════════════════════════════════════════════════════════════════════
        // DERIVED PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📄 Gets the spatial center coordinate point of the bounding box.</summary>
        public Vec3F<T> Center
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                T two = T.One + T.One;

                return new Vec3F<T>(
                    (Min.X + Max.X) / two,
                    (Min.Y + Max.Y) / two,
                    (Min.Z + Max.Z) / two
                    );
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📄 Gets the full spatial size of the bounding box along every coordinate axis.</summary>
        public Vec3F<T> Size
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Max.Sub(Min);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📄 Gets the absolute half-extents of the bounding box along every coordinate axis.</summary>
        public Vec3F<T> Extents
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                T        two  = T.One + T.One;
                Vec3F<T> size = Size;

                return new Vec3F<T>(
                    size.X / two,
                    size.Y / two,
                    size.Z / two
                    );
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="Aabb{T}"/> struct with specified boundary corners.
        /// </summary>
        /// <param name="min">📦 <i>Initial minimum bounds coordinate of the box.</i></param>
        /// <param name="max">📦 <i>Initial maximum bounds coordinate of the box.</i></param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Aabb(
            Vec3F<T> min,
            Vec3F<T> max
            )
        {
            Min = min;
            Max = max;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // FACTORY METHODS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🏗️ Creates a bounding box enclosing the minimal spatial boundary containing all supplied coordinate points.</summary>
        /// <param name="points">📦 <i>Array span of three-dimensional coordinate values.</i></param>
        /// <returns>🏗️ <i>A new minimal bounding box enclosing all supplied coordinates.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Aabb<T> FromPoints(ReadOnlySpan<Vec3F<T>> points)
        {
            if (points.IsEmpty)
                throw new ArgumentException(
                    "Point collection must not be empty.",
                    nameof(points)
                    );

            Aabb<T> result = Empty;

            for (int i = 0; i < points.Length; i++)
            {
                result = result.Expand(points[i]);
            }

            return result;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🏗️ Creates a bounding box centered around a coordinate point offset by specified half-extents.</summary>
        /// <param name="center">📦 <i>Spatial center point coordinate.</i></param>
        /// <param name="extents">📦 <i>Absolute half-extents along the spatial axes.</i></param>
        /// <returns>🏗️ <i>A new bounding box instance.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Aabb<T> FromCenterExtents(
            Vec3F<T> center,
            Vec3F<T> extents
            )
        {
            if (extents.X < T.Zero ||
                extents.Y < T.Zero ||
                extents.Z < T.Zero)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(extents),
                    "Extents must be non-negative."
                    );
            }
            
            return new(
                center.Sub(extents),
                center.Add(extents)
                );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CORE OPERATIONS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔍 Determines whether a given three-dimensional coordinate point lies on the surface of or inside the bounding box boundary fields.</summary>
        /// <param name="point">📦 <i>Target position coordinate point to test.</i></param>
        /// <returns>🚩 <i>True if the coordinate location is contained within boundaries; otherwise false.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Contains(Vec3F<T> point)
            => point.X >= Min.X && point.X <= Max.X
            && point.Y >= Min.Y && point.Y <= Max.Y
            && point.Z >= Min.Z && point.Z <= Max.Z;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔍 Determines whether a given target bounding box boundary overlaps with this bounding box instance.</summary>
        /// <param name="other">📦 <i>The target bounding box to test for overlap intersection.</i></param>
        /// <returns>🚩 <i>True if the bounding boxes intersect; otherwise false.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Intersects(Aabb<T> other)
            => Min.X <= other.Max.X && Max.X >= other.Min.X
            && Min.Y <= other.Max.Y && Max.Y >= other.Min.Y
            && Min.Z <= other.Max.Z && Max.Z >= other.Min.Z;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔄 Calculates the union consolidation of this bounding box and another target instance, returning a minimal containing box.</summary>
        /// <param name="other">📦 <i>The other bounding box operand.</i></param>
        /// <returns>🔄 <i>A new consolidated bounding box.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Aabb<T> Union(Aabb<T> other)
            => new(
                Vec3F<T>.Min(Min, other.Min),
                Vec3F<T>.Max(Max, other.Max)
                );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔄 Expands this bounding box boundary configuration to contain an additional coordinate point.</summary>
        /// <param name="point">📦 <i>Additional target coordinate point to enclose.</i></param>
        /// <returns>🔄 <i>A new expanded bounding box instance.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Aabb<T> Expand(Vec3F<T> point)
            => new(
                Vec3F<T>.Min(Min, point),
                Vec3F<T>.Max(Max, point)
                );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Expands this bounding box uniformly outward along all axes by a specified margin amount.
        /// </summary>
        /// <param name="amount">📦 <i>The positive expansion margin applied to all sides.</i></param>
        /// <returns>🔄 <i>A new enlarged bounding box instance.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Aabb<T> Inflate(T amount)
        {
            if (amount < T.Zero)
                throw new ArgumentOutOfRangeException(
                    nameof(amount),
                    "Inflation amount must be non-negative."
                    );

            Vec3F<T> delta = new(
                amount,
                amount,
                amount
                );

            return new Aabb<T>(
                Min.Sub(delta),
                Max.Add(delta)
                );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Contracts this bounding box uniformly inward along all axes by a specified margin amount.
        /// </summary>
        /// <param name="amount">📦 <i>The positive contraction margin applied to all sides.</i></param>
        /// <returns>🔄 <i>A new reduced bounding box instance.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Aabb<T> Shrink(T amount)
        {
            if (amount < T.Zero)
                throw new ArgumentOutOfRangeException(
                    nameof(amount),
                    "Shrink amount must be non-negative."
                    );

            Vec3F<T> delta = new(
                amount,
                amount,
                amount
                );

            return new Aabb<T>(
                Min.Add(delta),
                Max.Sub(delta)
                );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔍 Identifies the closest available spatial position coordinate on or inside the bounding box from a specified external coordinate point.</summary>
        /// <param name="point">📦 <i>The external position coordinate point to project onto boundaries.</i></param>
        /// <returns>🔍 <i>A cloned or clamped coordinate point residing within boundary fields.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec3F<T> ClosestPoint(Vec3F<T> point)
            => point.Clamp(
                Min,
                Max
                );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔍 Calculates the squared distance from an external coordinate point to this bounding box volume boundary.</summary>
        /// <param name="point">📦 <i>The external coordinate point to measure distance from.</i></param>
        /// <returns>🔍 <i>The squared distance scalar value; zero if the target coordinate resides inside boundaries.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T DistanceSquared(Vec3F<T> point)
            => ClosestPoint(point).DistanceSquared(point);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔍 Calculates the absolute distance from an external coordinate point to this bounding box volume boundary.</summary>
        /// <param name="point">📦 <i>The external coordinate point to measure distance from.</i></param>
        /// <returns>🔍 <i>The distance scalar value; zero if the target coordinate resides inside boundaries.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T Distance(Vec3F<T> point)
            => ClosestPoint(point).Distance(point);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔍 Performs a spatial intersection raycast on the bounding box using direct slab intersection algorithms.
        /// </summary>
        /// <param name="origin">📦 <i>The three-dimensional coordinate where the intersection ray begins.</i></param>
        /// <param name="direction">🧭 <i>The directional path vector of the target ray. Must be normalized for distance results to correspond to world distances.</i></param>
        /// <param name="distance">📦 <i>Outputs the calculated travel distance along the ray segment; zero if the starting point is already within the box volume.</i></param>
        /// <returns>🚩 <i>True if the query ray successfully pierces the bounds of the bounding box; otherwise false.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Raycast(
            Vec3F<T> origin,
            Vec3F<T> direction,
            out T    distance
            )
        {
            T tMin = T.Zero;
            T tMax = T.PositiveInfinity;

            if (!SlabIntersect(
                origin.X,
                direction.X,
                Min.X,
                Max.X,
                ref tMin,
                ref tMax
                ) ||
                !SlabIntersect(
                    origin.Y,
                    direction.Y,
                    Min.Y,
                    Max.Y,
                    ref tMin,
                    ref tMax
                    ) ||
                !SlabIntersect(
                    origin.Z,
                    direction.Z,
                    Min.Z,
                    Max.Z,
                    ref tMin,
                    ref tMax
                    ))
            {
                distance = T.Zero;

                return false;
            }

            distance =
                tMin < T.Zero
                ? T.Zero
                : tMin;

            return true;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Calculates a minimal containing bounding box that completely encapsulates this box after applying a 4×4 spatial matrix transform.
        /// </summary>
        /// <remarks>
        ///     🚀 Implements Arvo's fast bounding box transformation method (reprojecting center/extents using absolute matrix row values) instead of converting all eight corners individually.
        /// </remarks>
        /// <param name="matrix">📦 <i>The spatial transformation matrix to apply.</i></param>
        /// <returns>🔄 <i>A new enclosing bounding box fitting the transformed domain.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Aabb<T> TransformedBy(Mat4x4<T> matrix)
        {
            Vec3F<T> center  = Center;
            Vec3F<T> extents = Extents;

            Vec3F<T> newCenter = matrix.TransformPoint(center);

            T newExtendsX =
                T.Abs(extents.X * matrix.M11) +
                T.Abs(extents.Y * matrix.M21) +
                T.Abs(extents.Z * matrix.M31);
            T newExtendsY =
                T.Abs(extents.X * matrix.M12) +
                T.Abs(extents.Y * matrix.M22) +
                T.Abs(extents.Z * matrix.M32);
            T newExtendsZ = 
                T.Abs(extents.X * matrix.M13) +
                T.Abs(extents.Y * matrix.M23) +
                T.Abs(extents.Z * matrix.M33);

            Vec3F<T> newExtents = new(
                newExtendsX,
                newExtendsY,
                newExtendsZ
                );

            return FromCenterExtents(
                newCenter,
                newExtents
                );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // OPERATORS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚩 Evaluates component-wise boundary equality between two bounding box instances.</summary>
        /// <param name="a">📦 <i>First bounding box operand.</i></param>
        /// <param name="b">📦 <i>Second bounding box operand.</i></param>
        /// <returns>🚩 <i>True if both boxes have identical Min and Max values; otherwise false.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator
            == (Aabb<T> a, Aabb<T> b)
            => a.Equals(b);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚩 Evaluates component-wise boundary inequality between two bounding box instances.</summary>
        /// <param name="a">📦 <i>First bounding box operand.</i></param>
        /// <param name="b">📦 <i>Second bounding box operand.</i></param>
        /// <returns>🚩 <i>True if any corner coordinates differ; otherwise false.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator
            != (Aabb<T> a, Aabb<T> b)
            => !a.Equals(b);

        // ════════════════════════════════════════════════════════════════════════════════
        // EQUALITY / DIAGNOSTICS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚩 Evaluates boundary equality against another bounding box of the same numeric component type.</summary>
        /// <param name="other">📦 <i>Target bounding box instance to compare.</i></param>
        /// <returns>🚩 <i>True if both Min and Max corners match; otherwise false.</i></returns>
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

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>⚙️ Performs narrow-phase interval evaluation of slab intersection boundaries on a specific single coordinate axis.</summary>
        /// <param name="origin">📦 <i>The ray's starting coordinate offset along the targeted dimension.</i></param>
        /// <param name="direction">🧭 <i>The direction component weight along the targeted dimension.</i></param>
        /// <param name="slabMin">📦 <i>Minimum coordinate bounds of this axis slab.</i></param>
        /// <param name="slabMax">📦 <i>Maximum coordinate bounds of this axis slab.</i></param>
        /// <param name="tMin">🔄 <i>Reference tracker tracking the minimal transaction entry distance limit.</i></param>
        /// <param name="tMax">🔄 <i>Reference tracker tracking the maximum transaction departure distance limit.</i></param>
        /// <returns>🚩 <i>True if the ongoing intersection interval remains mathematically valid; otherwise false.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static bool SlabIntersect(
            T     origin,
            T     direction,
            T     slabMin,
            T     slabMax,
            ref T tMin,
            ref T tMax
            )
        {
            if (T.Abs(direction) < MathConstants<T>.GeometryEpsilon)
            {
                // ═══ Ray is parallel to this axis's slab — only valid if
                // ═══ the origin already lies within it.
                return origin >= slabMin
                    && origin <= slabMax;
            }

            T invDirection = T.One    / direction;
            T t1           = (slabMin - origin) * invDirection;
            T t2           = (slabMax - origin) * invDirection;

            if (t1 > t2)
                (t1, t2) = (t2, t1);

            tMin = T.Max(tMin, t1);
            tMax = T.Min(tMax, t2);

            return tMin <= tMax;
        }
    }
}
