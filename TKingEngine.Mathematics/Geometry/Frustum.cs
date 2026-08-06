using System.Numerics;
using System.Runtime.CompilerServices;

using TKingEngine.Mathematics.Albredo;
using TKingEngine.Mathematics.Albredo.Vector3;

namespace TKingEngine.Mathematics.Geometry
{
    // ════════════════════════════════════════════════════════════════════════════════
    // FRUSTUM PLANE INDEX
    // ════════════════════════════════════════════════════════════════════════════════
    /// <summary>🚩 Identifies one of the six planes defining a <see cref="Frustum{T}"/> bounding volume.</summary>
    public enum FrustumPlane
    {
        /// <summary>⬅️ Left Component</summary>
        Left,
        /// <summary>➡️ Right Component</summary>
        Right,
        /// <summary>⬇️ Bottom Component</summary>
        Bottom,
        /// <summary>⬆️ Top Component</summary>
        Top,
        /// <summary>↙️ Near Component</summary>
        Near,
        /// <summary>↗️ Far Component</summary>
        Far
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // FRUSTUM
    // ════════════════════════════════════════════════════════════════════════════════
    /// <summary>
    ///     📋 <b>Camera view frustum volume</b> represented as six inward-facing spatial clipping planes, primarily used for visibility culling.
    /// </summary>
    /// <typeparam name="T"><i>Numeric floating-point scalar type constrained to .NET generic math interfaces <see cref="IFloatingPointIeee754{TSelf}"/> and <see cref="IMinMaxValue{T}"/>.</i></typeparam>
    /// <remarks>
    ///     <para>
    ///         Constructed from a combined view-projection transformation matrix using standard Gribb-Hartmann clipping plane extraction algorithms.
    ///     </para>
    ///     <para>
    ///         ⚠️ <b>Convention-dependent:</b> <see cref="FromViewProjection"/> combines columns of the combined matrix (rather than rows) because <see cref="Mat4x4{T}"/> uses row-vector vector multiplication (<c>v' = v · M</c>). If the underlying matrix system changes to column-vectors, the plane extraction logic must be adjusted to row extractions.
    ///     </para>
    ///     <para>
    ///         ⚠️ <b>Z-Buffer Depth Range:</b> This structure assumes a 0..1 depth range coordinate setup (Vulkan/Direct3D style), matching projection matrices produced via <see cref="Mat4x4{T}.CreatePerspective"/>. If using projection matrices targeting -1..1 ranges (OpenGL style), the near plane extraction formula must alter.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="Plane{T}"/>
    ///         <seealso cref="Aabb{T}"/>
    ///         <seealso cref="Mat4x4{T}"/>
    ///     </para>
    /// </remarks>
    public readonly struct Frustum<T> :
        IEquatable<Frustum<T>> where T:
        IFloatingPointIeee754<T>,
        IMinMaxValue<T>
    {
        /// <summary>📦 The Left Clipping Plane - Boundary plane definition.</summary>
        public readonly Plane<T> Left;
        /// <summary>📦 The Right Clipping Plane - Boundary plane definition.</summary>
        public readonly Plane<T> Right;
        /// <summary>📦 The Bottom Clipping Plane - Boundary plane definition.</summary>
        public readonly Plane<T> Bottom;
        /// <summary>📦 The Top Clipping Plane - Boundary plane definition.</summary>
        public readonly Plane<T> Top;
        /// <summary>📦 The Near Clipping Plane - Boundary plane definition.</summary>
        public readonly Plane<T> Near;
        /// <summary>📦 The Far Clipping Plane - Boundary plane definition.</summary>
        public readonly Plane<T> Far;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="Frustum{T}"/> struct of six explicit clipping planes.
        /// </summary>
        /// <param name="left">📦 <i>The left boundary clipping plane configuration.</i></param>
        /// <param name="right">📦 <i>The right boundary clipping plane configuration.</i></param>
        /// <param name="bottom">📦 <i>The bottom boundary clipping plane configuration.</i></param>
        /// <param name="top">📦 <i>The top boundary clipping plane configuration.</i></param>
        /// <param name="near">📦 <i>The near boundary clipping plane configuration.</i></param>
        /// <param name="far">📦 <i>The far boundary clipping plane configuration.</i></param>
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

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧭 Gets the clipping plane associated with the specified frustum plane index key.
        /// </summary>
        /// <param name="plane">📦 <i>The target frustum plane index key to query.</i></param>
        /// <returns>📦 <i>The corresponding boundary plane definition.</i></returns>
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

        // ════════════════════════════════════════════════════════════════════════════════
        // FACTORY METHODS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🏗️ 🧭 Extracts the six frustum bounding planes from a combined view-projection matrix.
        /// </summary>
        /// <remarks>
        ///     The matrix is processed as a row-vector multiplication matrix (<c>View * Projection</c>), combining column vectors appropriately.
        /// </remarks>
        /// <param name="vp">📦 <i>The combined view-projection transformation matrix.</i></param>
        /// <returns>🏗️ <i>A new view frustum instance containing the extracted planes.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Frustum<T> FromViewProjection(Mat4x4<T> vp)
        {
            // ═══ Row-vector convention → combine columns, not rows.
            Plane<T> left = new Plane<T>(
                new Vec3F<T>(
                    vp.M11 + vp.M14,
                    vp.M21 + vp.M24,
                    vp.M31 + vp.M34),
                    vp.M41 + vp.M44
                ).Normalize();

            Plane<T> right = new Plane<T>(
                new Vec3F<T>(
                    vp.M14 - vp.M11,
                    vp.M24 - vp.M21,
                    vp.M34 - vp.M31),
                    vp.M44 - vp.M41
                ).Normalize();

            Plane<T> bottom = new Plane<T>(
                new Vec3F<T>(
                    vp.M12 + vp.M14,
                    vp.M22 + vp.M24,
                    vp.M32 + vp.M34),
                    vp.M42 + vp.M44
                ).Normalize();

            Plane<T> top = new Plane<T>(
                new Vec3F<T>(
                    vp.M14 - vp.M12,
                    vp.M24 - vp.M22,
                    vp.M34 - vp.M32),
                    vp.M44 - vp.M42
                ).Normalize();

            Plane<T> near = new Plane<T>(
                new Vec3F<T>(
                    vp.M13,
                    vp.M23,
                    vp.M33),
                    vp.M43
                ).Normalize();

            Plane<T> far = new Plane<T>(
                new Vec3F<T>(
                    vp.M14 - vp.M13,
                    vp.M24 - vp.M23,
                    vp.M34 - vp.M33),
                    vp.M44 - vp.M43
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

        // ════════════════════════════════════════════════════════════════════════════════
        // CORE OPERATIONS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔍 Determines whether a given three-dimensional coordinate point lies inside all six frustum clipping planes.</summary>
        /// <param name="point">📦 <i>Target position coordinate point to test.</i></param>
        /// <returns>🚩 <i>True if the coordinate location is entirely contained within the frustum; otherwise false.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Contains(Vec3F<T> point)
            => Left.DistanceToPoint(point)   >= T.Zero
            && Right.DistanceToPoint(point)  >= T.Zero
            && Bottom.DistanceToPoint(point) >= T.Zero
            && Top.DistanceToPoint(point)    >= T.Zero
            && Near.DistanceToPoint(point)   >= T.Zero
            && Far.DistanceToPoint(point)    >= T.Zero;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔍 Determines whether a given axis-aligned bounding box lies at least partially inside the frustum volume.
        /// </summary>
        /// <remarks>
        ///     🚀 Implements the "positive vertex" intersection test: for each plane, only the AABB corner furthest in direction of the plane's normal is evaluated. If that corner lies behind the plane, the entire box is culled out. This represents a highly optimized culling pass.
        ///     <para>
        ///         ⚠️ This approach is conservative and may return false-positives under specific bounding corner configurations (reporting intersections that exist outside corners). This behavior is generally acceptable for visibility processing.
        ///     </para>
        /// </remarks>
        /// <param name="box">📦 <i>Target axis-aligned bounding box to test for frustum intersection.</i></param>
        /// <returns>🚩 <i>True if the bounding box intersects or lies inside the frustum; otherwise false.</i></returns>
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

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>⚙️ Tests whether the farthest corner vertex of an axis-aligned bounding box lies on the positive side of a specified clipping plane.</summary>
        /// <param name="plane">📦 <i>The clipping plane boundary.</i></param>
        /// <param name="box">📦 <i>The target bounding box.</i></param>
        /// <returns>🚩 <i>True if the positive vertex lies in front of or touches the plane; otherwise false.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static bool IsInFrontOfOrIntersecting(
            Plane<T> plane,
            Aabb<T>  box
            )
        {
            Vec3F<T> positiveVertex = new(
                plane.Normal.X >= T.Zero ? box.Max.X : box.Min.X,
                plane.Normal.Y >= T.Zero ? box.Max.Y : box.Min.Y,
                plane.Normal.Z >= T.Zero ? box.Max.Z : box.Min.Z
            );

            return plane.DistanceToPoint(positiveVertex) >= T.Zero;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // OPERATORS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚩 Evaluates component-wise equality between two frustum boundary configurations.</summary>
        /// <param name="a">📦 <i>First frustum operand.</i></param>
        /// <param name="b">📦 <i>Second frustum operand.</i></param>
        /// <returns>🚩 <i>True if all corresponding planes of both frustums match; otherwise false.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator
            == (Frustum<T> a, Frustum<T> b)
            => a.Equals(b);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚩 Evaluates component-wise inequality between two frustum boundary configurations.</summary>
        /// <param name="a">📦 <i>First frustum operand.</i></param>
        /// <param name="b">📦 <i>Second frustum operand.</i></param>
        /// <returns>🚩 <i>True if any corresponding plane differs; otherwise false.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator
            != (Frustum<T> a,Frustum<T> b)
            => !a.Equals(b);

        // ════════════════════════════════════════════════════════════════════════════════
        // EQUALITY / DIAGNOSTICS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚩 Evaluates equality against another view frustum of the same numeric component type.</summary>
        /// <param name="other">📦 <i>Target frustum instance to compare.</i></param>
        /// <returns>🚩 <i>True if all inward-facing planes are equal; otherwise false.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(Frustum<T> other)
            => Left.Equals(other.Left)
            && Right.Equals(other.Right)
            && Bottom.Equals(other.Bottom)
            && Top.Equals(other.Top)
            && Near.Equals(other.Near)
            && Far.Equals(other.Far);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public override bool Equals(object? obj)
            => obj is Frustum<T> other
            && Equals(other);

        // ════════════════════════════════════════════════════════════════════════════════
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

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public override string ToString()
            => $"Left: {Left}, Right: {Right}, Bottom: {Bottom}, Top: {Top}, Near: {Near}, Far: {Far}";
    }
}
