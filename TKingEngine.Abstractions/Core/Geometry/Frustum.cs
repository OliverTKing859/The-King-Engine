using System.Numerics;
using System.Runtime.CompilerServices;

using TKingEngine.Abstractions.Core.Mathematics;

namespace TKingEngine.Abstractions.Core.Geometry
{
    // ════════════════════════════════════════════════════════════
    // FRUSTUM PLANE INDEX
    // ════════════════════════════════════════════════════════════
    /// <summary>🚩 Identifies one of the six planes of a <see cref="Frustum{T}"/>.</summary>
    public enum FrustumPlane
    {
        Left,
        Right,
        Bottom,
        Top,
        Near,
        Far
    }

    // ════════════════════════════════════════════════════════════
    // FRUSTUM
    // ════════════════════════════════════════════════════════════
    /// <summary>
    ///     📦 Represents a camera's view frustum as six inward-facing
    ///     planes, used for visibility culling.
    /// </summary>
    /// <typeparam name="T">
    ///     The floating-point component type implementing
    ///     <see cref="IFloatingPointIeee754{TSelf}"/>.
    /// </typeparam>
    /// <remarks>
    ///     <para>
    ///         Built from a combined view-projection matrix via the
    ///         Gribb-Hartmann plane extraction method. This type has
    ///         zero dependency on any external math library.
    ///     </para>
    ///
    ///     <para>
    ///         ⚠️ <b>Convention-dependent.</b> <see cref="FromViewProjection"/>
    ///         combines the matrix's <i>columns</i> (not rows) to
    ///         derive each plane, because <see cref="Mat4X4{T}"/> uses
    ///         row-vector multiplication (<c>v' = v · M</c>). If you
    ///         ever change <see cref="Mat4X4{T}"/> to column-vector
    ///         convention, this extraction must switch to rows —
    ///         otherwise you'll get six planes that look plausible but
    ///         cull the wrong geometry, with no compiler error to catch it.
    ///     </para>
    ///
    ///     <para>
    ///         ⚠️ Assumes a 0..1 depth range (Vulkan/D3D style), matching
    ///         <see cref="Mat4X4{T}.CreatePerspective"/>. If you build the
    ///         view-projection matrix from a different projection with a
    ///         -1..1 depth range (OpenGL style), the near-plane extraction
    ///         formula changes.
    ///     </para>
    /// </remarks>
    public readonly struct Frustum<T> :
        IEquatable<Frustum<T>>
        where T:
        IFloatingPointIeee754<T>,
        IMinMaxValue<T>
    {
        /// <summary>📦 The left clipping plane.</summary>
        public readonly Plane<T> Left;

        /// <summary>📦 The right clipping plane.</summary>
        public readonly Plane<T> Right;

        /// <summary>📦 The bottom clipping plane.</summary>
        public readonly Plane<T> Bottom;

        /// <summary>📦 The top clipping plane.</summary>
        public readonly Plane<T> Top;

        /// <summary>📦 The near clipping plane.</summary>
        public readonly Plane<T> Near;

        /// <summary>📦 The far clipping plane.</summary>
        public readonly Plane<T> Far;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>🚀 Initializes a new instance of the <see cref="Frustum{T}"/> struct from six explicit planes.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Frustum(
            Plane<T> left,
            Plane<T> right,
            Plane<T> bottom,
            Plane<T> top,
            Plane<T> near,
            Plane<T> far
            )
        {
            Left   = left;
            Right  = right;
            Bottom = bottom;
            Top    = top;
            Near   = near;
            Far    = far;
        }

        // ════════════════════════════════════════════════════════════
        /// <summary>📄 Gets the plane identified by <paramref name="plane"/>.</summary>
        public Plane<T> this[FrustumPlane plane]
            => plane switch
        {
            FrustumPlane.Left   => Left,
            FrustumPlane.Right  => Right,
            FrustumPlane.Bottom => Bottom,
            FrustumPlane.Top    => Top,
            FrustumPlane.Near   => Near,
            FrustumPlane.Far    => Far,

            _ => throw new ArgumentOutOfRangeException(nameof(plane))
        };

        // ════════════════════════════════════════════════════════════
        // FACTORY METHODS
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🏗️ 🧭 Extracts the six frustum planes from a combined
        ///     view-projection matrix (<c>View * Projection</c>, applied
        ///     in that order per this engine's row-vector convention).
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Frustum<T> FormViewProjection(Mat4x4<T> vp)
        {
            // ═══ Row-vector convention → combine columns, not rows.
            Plane<T> left = new Plane<T>(
                new Vec3D<T>(
                    vp.M11 + vp.M14,
                    vp.M21 + vp.M24,
                    vp.M31 + vp.M34),
                    vp.M41 + vp.M44
                ).Normalize();

            Plane<T> right = new Plane<T>(
                new Vec3D<T>(
                    vp.M14 - vp.M11,
                    vp.M24 - vp.M21,
                    vp.M34 - vp.M31),
                    vp.M44 - vp.M41
                ).Normalize();

            Plane<T> bottom = new Plane<T>(
                new Vec3D<T>(
                    vp.M12 + vp.M14,
                    vp.M22 + vp.M24,
                    vp.M32 + vp.M34),
                    vp.M42 + vp.M44
                ).Normalize();

            Plane<T> top = new Plane<T>(
                new Vec3D<T>(
                    vp.M14 - vp.M12,
                    vp.M24 - vp.M22,
                    vp.M34 - vp.M32),
                    vp.M44 - vp.M42
                ).Normalize();

            Plane<T> near = new Plane<T>(
                new Vec3D<T>(
                    vp.M13,
                    vp.M23,
                    vp.M33),
                    vp.M43
                ).Normalize();

            Plane<T> far = new Plane<T>(
                new Vec3D<T>(
                    vp.M13,
                    vp.M23,
                    vp.M33),
                    vp.M43
                ).Normalize();

            return new Frustum<T>(
                left,
                right,
                bottom,
                top,
                near,
                far
            );
        }

        // ════════════════════════════════════════════════════════════
        // CORE OPERATIONS
        // ════════════════════════════════════════════════════════════
        /// <summary>🔍 Determines whether <paramref name="point"/> lies inside all six planes.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Contains(
            Vec3D<T> point
            )
            => Left.DistanceToPoint(point)   >= T.Zero
            && Right.DistanceToPoint(point)  >= T.Zero
            && Bottom.DistanceToPoint(point) >= T.Zero
            && Top.DistanceToPoint(point)    >= T.Zero
            && Near.DistanceToPoint(point)   >= T.Zero
            && Far.DistanceToPoint(point)    >= T.Zero;

        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔍 Determines whether <paramref name="box"/> is at least
        ///     partially inside the frustum (i.e. NOT entirely outside
        ///     any single plane).
        /// </summary>
        /// <remarks>
        ///     🚀 Uses the "positive vertex" trick: for each plane,
        ///     only the AABB corner furthest along the plane's normal
        ///     needs to be tested. If even that corner is behind the
        ///     plane, the whole box is behind it — one test per plane
        ///     instead of eight.
        ///     <para>
        ///         ⚠️ This is a conservative test — it can report boxes
        ///         as "intersecting" that are actually just outside a
        ///         frustum corner (a well-known false-positive case for
        ///         this fast method). Acceptable for culling, since a
        ///         false positive only costs a wasted draw call, never
        ///         incorrect rendering.
        ///     </para>
        /// </remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Intersects(Aabb<T> box)
        {
            return IsInFrontOfOrIntersecting(Left, box)
                && IsInFrontOfOrIntersecting(Right, box)
                && IsInFrontOfOrIntersecting(Bottom, box)
                && IsInFrontOfOrIntersecting(Top, box)
                && IsInFrontOfOrIntersecting(Near, box)
                && IsInFrontOfOrIntersecting(Far, box);
        }

        // ════════════════════════════════════════════════════════════
        /// <summary>⚙️ Tests the AABB's positive vertex against a single plane.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static bool IsInFrontOfOrIntersecting(
            Plane<T> plane,
            Aabb<T> box
            )
        {
            Vec3D<T> positiveVertex = new(
                plane.Normal.X >= T.Zero ? box.Max.X : box.Min.X,
                plane.Normal.Y >= T.Zero ? box.Max.Y : box.Min.Y,
                plane.Normal.Z >= T.Zero ? box.Max.Z : box.Min.Z
            );

            return plane.DistanceToPoint(positiveVertex) >= T.Zero;
        }

        // ════════════════════════════════════════════════════════════
        // OPERATORS
        // ════════════════════════════════════════════════════════════
        /// <summary>✅ Determines whether two frustums are equal.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator ==(
            Frustum<T> a,
            Frustum<T> b
            ) => a.Equals(b);

        // ════════════════════════════════════════════════════════════
        /// <summary>✅ Determines whether two frustums are not equal.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator !=(
            Frustum<T> a,
            Frustum<T> b
            ) => !a.Equals(b);

        // ════════════════════════════════════════════════════════════
        // EQUALITY / DIAGNOSTICS
        // ════════════════════════════════════════════════════════════
        /// <summary>✅ Determines whether this frustum equals another.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(Frustum<T> other)
            => Left.Equals(other.Left)
            && Right.Equals(other.Right)
            && Bottom.Equals(other.Bottom)
            && Top.Equals(other.Top)
            && Near.Equals(other.Near)
            && Far.Equals(other.Far);

        // ════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public override bool Equals(object? obj)
            => obj is Frustum<T> other
            && Equals(other);

        // ════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public override int GetHashCode()
            => HashCode.Combine(
                Left,
                Right,
                Bottom,
                Top,
                Near,
                Far
        );

        // ════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public override string ToString()
            => $"Left: {Left}, Right: {Right}, Bottom: {Bottom}, Top: {Top}, Near: {Near}, Far: {Far}";
    }
}
