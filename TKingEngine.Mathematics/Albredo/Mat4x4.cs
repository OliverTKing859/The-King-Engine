using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

using TKingEngine.Mathematics.Albredo.Vector3;
using TKingEngine.Mathematics.Albredo.Vector4;
using TKingEngine.Mathematics.Constants;

namespace TKingEngine.Mathematics.Albredo
{
    // ════════════════════════════════════════════════════════════════════════════════
    // MATRIX 4X4 (GPU LAYOUT)
    // ════════════════════════════════════════════════════════════════════════════════
    /// <summary>
    ///     📋 <b>Sequential 4×4 float matrix layout</b> designed for native GPU buffer packing, uniform buffers, and push constants.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         This value type guarantees a contiguous sequential byte arrangement of sixteen standard 32-bit floating-point components.
    ///     </para>
    ///     <para>
    ///         It is explicitly tailored as an interop data structure for native graphics APIs rather than CPU gameplay calculations.
    ///     </para>
    ///     <para>
    ///         ⚠️ Dedicated to GPU data transport. For generic CPU-side matrix transformations, use <see cref="Mat4x4{T}"/>.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="Mat4x4{T}"/>
    ///     </para>
    /// </remarks>
    [StructLayout(LayoutKind.Sequential)]
    public struct Mat4x4
    {
        /// <summary>📦 The M11 component - Matrix component.</summary>
        public float M11;
        /// <summary>📦 The M12 component - Matrix component.</summary>
        public float M12;
        /// <summary>📦 The M13 component - Matrix component.</summary>
        public float M13;
        /// <summary>📦 The M14 component - Matrix component.</summary>
        public float M14;

        /// <summary>📦 The M21 component - Matrix component.</summary>
        public float M21;
        /// <summary>📦 The M22 component - Matrix component.</summary>
        public float M22;
        /// <summary>📦 The M23 component - Matrix component.</summary>
        public float M23;
        /// <summary>📦 The M24 component - Matrix component.</summary>
        public float M24;

        /// <summary>📦 The M31 component - Matrix component.</summary>
        public float M31;
        /// <summary>📦 The M32 component - Matrix component.</summary>
        public float M32;
        /// <summary>📦 The M33 component - Matrix component.</summary>
        public float M33;
        /// <summary>📦 The M34 component - Matrix component.</summary>
        public float M34;

        /// <summary>📦 The M41 component - Matrix component.</summary>
        public float M41;
        /// <summary>📦 The M42 component - Matrix component.</summary>
        public float M42;
        /// <summary>📦 The M43 component - Matrix component.</summary>
        public float M43;
        /// <summary>📦 The M44 component - Matrix component.</summary>
        public float M44;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="Mat4x4"/> struct with specified matrix components.
        /// </summary>
        /// <param name="m11">📦 <i>Initial M11 matrix component value.</i></param>
        /// <param name="m12">📦 <i>Initial M12 matrix component value.</i></param>
        /// <param name="m13">📦 <i>Initial M13 matrix component value.</i></param>
        /// <param name="m14">📦 <i>Initial M14 matrix component value.</i></param>
        /// <param name="m21">📦 <i>Initial M21 matrix component value.</i></param>
        /// <param name="m22">📦 <i>Initial M22 matrix component value.</i></param>
        /// <param name="m23">📦 <i>Initial M23 matrix component value.</i></param>
        /// <param name="m24">📦 <i>Initial M24 matrix component value.</i></param>
        /// <param name="m31">📦 <i>Initial M31 matrix component value.</i></param>
        /// <param name="m32">📦 <i>Initial M32 matrix component value.</i></param>
        /// <param name="m33">📦 <i>Initial M33 matrix component value.</i></param>
        /// <param name="m34">📦 <i>Initial M34 matrix component value.</i></param>
        /// <param name="m41">📦 <i>Initial M41 matrix component value.</i></param>
        /// <param name="m42">📦 <i>Initial M42 matrix component value.</i></param>
        /// <param name="m43">📦 <i>Initial M43 matrix component value.</i></param>
        /// <param name="m44">📦 <i>Initial M44 matrix component value.</i></param>
        public Mat4x4(
            float m11, float m12, float m13, float m14,
            float m21, float m22, float m23, float m24,
            float m31, float m32, float m33, float m34,
            float m41, float m42, float m43, float m44
            )
        {
            M11 = m11;
            M12 = m12;
            M13 = m13;
            M14 = m14;

            M21 = m21;
            M22 = m22;
            M23 = m23;
            M24 = m24;

            M31 = m31;
            M32 = m32;
            M33 = m33;
            M34 = m34;

            M41 = m41;
            M42 = m42;
            M43 = m43;
            M44 = m44;
        }
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // MATRIX 4X4 (GENERIC / CPU MATH)
    // ════════════════════════════════════════════════════════════════════════════════
    /// <summary>
    ///     📋 <b>Generic immutable 4×4 matrix struct</b> powering CPU-side three-dimensional transformations, camera view clipping, and perspective projections.
    /// </summary>
    /// <typeparam name="T"><i>Numeric floating-point scalar type constrained to .NET generic math interface <see cref="IFloatingPointIeee754{TSelf}"/>.</i></typeparam>
    /// <remarks>
    ///     <para>
    ///         Provides high-performance 4×4 matrix operations utilizing .NET Generic Math, operating independently of external graphics or vendor libraries.
    ///     </para>
    ///     <para>
    ///         Implements an immutable design pattern where all algebraic modifications produce new result instances.
    ///     </para>
    ///     <para>
    ///         ⚠️ <b>Conventions:</b> This system uses <b>row-vector</b> multiplication (<c>v' = v · M</c>, vector on the left)
    ///         with <b>row-major</b> storage — translation lives in the fourth row (<see cref="M41"/>, <see cref="M42"/>, <see cref="M43"/>).
    ///         This matches standard <c>System.Numerics</c> and MonoGame styles, which is the <i>opposite</i> of raw GLSL's column-vector convention (<c>M * v</c>).
    ///         When uploading to Vulkan or GLSL uniforms, either transpose this matrix or mark the uniform block with <c>layout(row_major)</c>.
    ///     </para>
    ///     <para>
    ///         ⚠️ <b>Coordinate System:</b> The perspective projection functions (e.g. <see cref="CreatePerspective"/>) and look-at view matrix creation (<see cref="CreateLookAt"/>)
    ///         assume a right-handed coordinate system and 0..1 depth mapping (Direct3D/Vulkan style, not OpenGL's -1..1).
    ///         Note that Vulkan's clip-space Y-axis points downward, which is conventionally corrected via a negative-height viewport (<c>VK_KHR_maintenance1</c>).
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="Mat4x4"/>
    ///         <seealso cref="Vec3D{T}"/>
    ///         <seealso cref="Vec4D{T}"/>
    ///         <seealso cref="Quat{T}"/>
    ///     </para>
    /// </remarks>
    public readonly struct Mat4x4<T> :
        IEquatable<Mat4x4<T>> where T :
        IFloatingPointIeee754<T>
    {
        /// <summary>📦 The M11 component - Immutable matrix component.</summary>
        public readonly T M11;
        /// <summary>📦 The M12 component - Immutable matrix component.</summary>
        public readonly T M12;
        /// <summary>📦 The M13 component - Immutable matrix component.</summary>
        public readonly T M13;
        /// <summary>📦 The M14 component - Immutable matrix component.</summary>
        public readonly T M14;

        /// <summary>📦 The M21 component - Immutable matrix component.</summary>
        public readonly T M21;
        /// <summary>📦 The M22 component - Immutable matrix component.</summary>
        public readonly T M22;
        /// <summary>📦 The M23 component - Immutable matrix component.</summary>
        public readonly T M23;
        /// <summary>📦 The M24 component - Immutable matrix component.</summary>
        public readonly T M24;

        /// <summary>📦 The M31 component - Immutable matrix component.</summary>
        public readonly T M31;
        /// <summary>📦 The M32 component - Immutable matrix component.</summary>
        public readonly T M32;
        /// <summary>📦 The M33 component - Immutable matrix component.</summary>
        public readonly T M33;
        /// <summary>📦 The M34 component - Immutable matrix component.</summary>
        public readonly T M34;

        /// <summary>📦 The M41 component - Immutable matrix component.</summary>
        public readonly T M41;
        /// <summary>📦 The M42 component - Immutable matrix component.</summary>
        public readonly T M42;
        /// <summary>📦 The M43 component - Immutable matrix component.</summary>
        public readonly T M43;
        /// <summary>📦 The M44 component - Immutable matrix component.</summary>
        public readonly T M44;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="Mat4x4{T}"/> struct with specified floating-point components.
        /// </summary>
        /// <param name="m11">📦 <i>Initial M11 matrix component value.</i></param>
        /// <param name="m12">📦 <i>Initial M12 matrix component value.</i></param>
        /// <param name="m13">📦 <i>Initial M13 matrix component value.</i></param>
        /// <param name="m14">📦 <i>Initial M14 matrix component value.</i></param>
        /// <param name="m21">📦 <i>Initial M21 matrix component value.</i></param>
        /// <param name="m22">📦 <i>Initial M22 matrix component value.</i></param>
        /// <param name="m23">📦 <i>Initial M23 matrix component value.</i></param>
        /// <param name="m24">📦 <i>Initial M24 matrix component value.</i></param>
        /// <param name="m31">📦 <i>Initial M31 matrix component value.</i></param>
        /// <param name="m32">📦 <i>Initial M32 matrix component value.</i></param>
        /// <param name="m33">📦 <i>Initial M33 matrix component value.</i></param>
        /// <param name="m34">📦 <i>Initial M34 matrix component value.</i></param>
        /// <param name="m41">📦 <i>Initial M41 matrix component value.</i></param>
        /// <param name="m42">📦 <i>Initial M42 matrix component value.</i></param>
        /// <param name="m43">📦 <i>Initial M43 matrix component value.</i></param>
        /// <param name="m44">📦 <i>Initial M44 matrix component value.</i></param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Mat4x4(
            T m11, T m12, T m13, T m14,
            T m21, T m22, T m23, T m24,
            T m31, T m32, T m33, T m34,
            T m41, T m42, T m43, T m44
            )
        {
            M11 = m11;
            M12 = m12;
            M13 = m13;
            M14 = m14;

            M21 = m21;
            M22 = m22;
            M23 = m23;
            M24 = m24;

            M31 = m31;
            M32 = m32;
            M33 = m33;
            M34 = m34;

            M41 = m41;
            M42 = m42;
            M43 = m43;
            M44 = m44;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧭 Gets the element at the specified zero-based row and column coordinates.
        /// </summary>
        /// <param name="row">📦 <i>Zero-based matrix row index (0 to 3).</i></param>
        /// <param name="col">📦 <i>Zero-based matrix column index (0 to 3).</i></param>
        /// <returns>📦 <i>The matrix component value stored at the coordinates.</i></returns>
        public T this[int row, int col]
            => (row, col) switch
            {
                (0, 0) => M11,
                (0, 1) => M12,
                (0, 2) => M13,
                (0, 3) => M14,

                (1, 0) => M21,
                (1, 1) => M22,
                (1, 2) => M23,
                (1, 3) => M24,

                (2, 0) => M31,
                (2, 1) => M32,
                (2, 2) => M33,
                (2, 3) => M34,

                (3, 0) => M41,
                (3, 1) => M42,
                (3, 2) => M43,
                (3, 3) => M44,

                _ => throw new ArgumentOutOfRangeException($"({row},{col}) is not a valid Mat4X4 index (0..3, 0..3).")
            };

        // ════════════════════════════════════════════════════════════════════════════════
        // STATIC CONSTANTS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚀 Gets the static identity matrix representing a state of zero geometric transformation.</summary>
        public static Mat4x4<T> Identity
            => new(
                T.One,  T.Zero, T.Zero, T.Zero,
                T.Zero, T.One,  T.Zero, T.Zero,
                T.Zero, T.Zero, T.One,  T.Zero,
                T.Zero, T.Zero, T.Zero, T.One
        );

        // ════════════════════════════════════════════════════════════════════════════════
        // FACTORY METHODS — BASIC TRANSFORMS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🏗️ Creates a translation matrix from a three-dimensional displacement vector.</summary>
        /// <param name="translation">📦 <i>Three-dimensional position displacement offsets.</i></param>
        /// <returns>🏗️ <i>A new translation matrix instance.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Mat4x4<T> CreateTranslation(Vec3F<T> translation)
            => new(
                T.One,         T.Zero,        T.Zero,        T.Zero,
                T.Zero,        T.One,         T.Zero,        T.Zero,
                T.Zero,        T.Zero,        T.One,         T.Zero,
                translation.X, translation.Y, translation.Z, T.One
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🏗️ Creates a non-uniform scaling matrix along three-dimensional spatial axes.</summary>
        /// <param name="scale">📦 <i>Scaling factors on the X, Y, and Z axes.</i></param>
        /// <returns>🏗️ <i>A new scaling matrix instance.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Mat4x4<T> CreateScale(Vec3F<T> scale)
            => new(
                scale.X, T.Zero,  T.Zero,  T.Zero,
                T.Zero,  scale.Y, T.Zero,  T.Zero,
                T.Zero,  T.Zero,  scale.Z, T.Zero,
                T.Zero,  T.Zero,  T.Zero,  T.One
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🏗️ Creates a uniform scaling matrix mapping identical scaling across all three-dimensional spatial axes.</summary>
        /// <param name="scale">📦 <i>Uniform scaling factor to apply.</i></param>
        /// <returns>🏗️ <i>A new uniform scaling matrix instance.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Mat4x4<T> CreateScale(T scale)
            => CreateScale(new Vec3F<T>(
                scale,
                scale,
                scale
            )
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🏗️ Creates a matrix representing a rotation around the X-axis.</summary>
        /// <param name="angleRadians">📦 <i>The rotation angle measured in radians.</i></param>
        /// <returns>🏗️ <i>A new X-axis rotation matrix.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Mat4x4<T> CreateRotationX(T angleRadians)
        {
            T sin = T.Sin(angleRadians);
            T cos = T.Cos(angleRadians);

            return new Mat4x4<T>(
                T.One,   T.Zero, T.Zero, T.Zero,
                T.Zero,  cos,    sin,    T.Zero,
                T.Zero, -sin,    cos,    T.Zero,
                T.Zero,  T.Zero, T.Zero, T.One
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🏗️ Creates a matrix representing a rotation around the Y-axis.</summary>
        /// <param name="angleRadians">📦 <i>The rotation angle measured in radians.</i></param>
        /// <returns>🏗️ <i>A new Y-axis rotation matrix.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Mat4x4<T> CreateRotationY(T angleRadians)
        {
            T sin = T.Sin(angleRadians);
            T cos = T.Cos(angleRadians);

            return new Mat4x4<T>(
                cos,    T.Zero, -sin,    T.Zero,
                T.Zero, T.One,   T.Zero, T.Zero,
                sin,    T.Zero,  cos,    T.Zero,
                T.Zero, T.Zero,  T.Zero, T.One
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🏗️ Creates a matrix representing a rotation around the Z-axis.</summary>
        /// <param name="angleRadians">📦 <i>The rotation angle measured in radians.</i></param>
        /// <returns>🏗️ <i>A new Z-axis rotation matrix.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Mat4x4<T> CreateRotationZ(T angleRadians)
        {
            T sin = T.Sin(angleRadians);
            T cos = T.Cos(angleRadians);

            return new Mat4x4<T>(
                 cos,    sin,    T.Zero, T.Zero,
                -sin,    cos,    T.Zero, T.Zero,
                 T.Zero, T.Zero, T.One,  T.Zero,
                 T.Zero, T.Zero, T.Zero, T.One
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🏗️ Creates a rotation matrix from a rotation quaternion instance.</summary>
        /// <param name="q">📦 <i>The rotation quaternion configuration.</i></param>
        /// <returns>🏗️ <i>A new rotation matrix matching the quaternion orientation.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Mat4x4<T> CreateFromQuaternion(Quat<T> q)
        {
            T two = T.One + T.One;

            T xx = q.X * q.X, yy = q.Y * q.Y, zz = q.Z * q.Z;
            T xy = q.X * q.Y, xz = q.X * q.Z, yz = q.Y * q.Z;
            T wx = q.W * q.X, wy = q.W * q.Y, wz = q.W * q.Z;

            return new Mat4x4<T>(
                T.One - two * (yy + zz), two   * (xy + wz),       two   * (xz - wy),       T.Zero,
                two   * (xy - wz),       T.One - two * (xx + zz), two   * (yz + wx),       T.Zero,
                two   * (xz + wy),       two   * (yz - wx),       T.One - two * (xx + yy), T.Zero,
                T.Zero,                  T.Zero,                  T.Zero,                  T.One
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // FACTORY METHODS — CAMERA
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🏗️ 🧭 Creates a right-handed view matrix looking from a camera location coordinate toward a focus target point.
        /// </summary>
        /// <param name="eye">📦 <i>The position coordinate of the camera eye focal center.</i></param>
        /// <param name="target">📦 <i>The coordinate of the object being observed.</i></param>
        /// <param name="up">🧭 <i>The direction vector defining the world space upward orientation (typically UnitY).</i></param>
        /// <returns>🏗️ <i>A new right-handed view matrix instance.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Mat4x4<T> CreateLookAt(
            Vec3F<T> eye,
            Vec3F<T> target,
            Vec3F<T> up
            )
        {
            Vec3F<T> forward = eye.Sub(target);

            if (forward.LengthSquared() <= MathConstants<T>.NormalizationEpsilon)
                return Identity;

            Vec3F<T> zAxis = eye.Sub(target).Normalize();   // ═══ backward
            Vec3F<T> xAxis = up.Cross(zAxis).Normalize();   // ═══ right

            if (xAxis.LengthSquared() <= MathConstants<T>.NormalizationEpsilon)
            {
                xAxis = Vec3F<T>.UnitX.Cross(zAxis);

                if (xAxis.LengthSquared() <= MathConstants<T>.NormalizationEpsilon)
                {
                    xAxis = Vec3F<T>.UnitY.Cross(zAxis);
                }
            }

            xAxis = xAxis.Normalize();

            Vec3F<T> yAxis = zAxis.Cross(xAxis);            // ═══ up (re-orthogonalized)

            return new Mat4x4<T>(
                 xAxis.X,         yAxis.X,         zAxis.X,        T.Zero,
                 xAxis.Y,         yAxis.Y,         zAxis.Y,        T.Zero,
                 xAxis.Z,         yAxis.Z,         zAxis.Z,        T.Zero,
                -xAxis.Dot(eye), -yAxis.Dot(eye), -zAxis.Dot(eye), T.One
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🏗️ 🧭 Creates a right-handed perspective projection matrix with a zero-to-one near-to-far depth range.
        /// </summary>
        /// <remarks>
        ///     ⚠️ The output projection maps depth buffers in range of 0 (near) to 1 (far), optimized for modern APIs like Vulkan or Direct3D.
        /// </remarks>
        /// <param name="fovYRadians">📦 <i>Vertical field of view projection boundary angle, measured in radians.</i></param>
        /// <param name="aspectRatio">📦 <i>Viewport aspect ratio (width divided by height).</i></param>
        /// <param name="near">📦 <i>Distance to the near coordinate clip boundary plane. Must be positive.</i></param>
        /// <param name="far">📦 <i>Distance to the far coordinate clip boundary plane. Must be greater than nearby bounds.</i></param>
        /// <returns>🏗️ <i>A new perspective projection matrix.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Mat4x4<T> CreatePerspective(T fovYRadians, T aspectRatio, T near, T far)
        {
            if (aspectRatio <= T.Zero)
                throw new ArgumentOutOfRangeException(nameof(aspectRatio));
            if (near <= T.Zero)
                throw new ArgumentOutOfRangeException(nameof(near));
            if (far <= near)
                throw new ArgumentOutOfRangeException(nameof(far));

            T two = T.One + T.One;
            T yScale = T.One / T.Tan(fovYRadians / two);
            T xScale = yScale / aspectRatio;
            T zRange = far / (near - far);

            return new Mat4x4<T>(
                xScale, T.Zero, T.Zero, T.Zero,
                T.Zero, yScale, T.Zero, T.Zero,
                T.Zero, T.Zero, zRange, -T.One,
                T.Zero, T.Zero, near * zRange, T.Zero);
        }

        /// <summary>Creates a right-handed orthographic projection with a zero-to-one depth range.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Mat4x4<T> CreateOrthographic(T left, T right, T bottom, T top, T near, T far)
        {
            if (left >= right)
                throw new ArgumentOutOfRangeException(nameof(left));
            if (bottom >= top)
                throw new ArgumentOutOfRangeException(nameof(bottom));
            if (near <= T.Zero)
                throw new ArgumentOutOfRangeException(nameof(near));
            if (far <= near)
                throw new ArgumentOutOfRangeException(nameof(far));

            T two = T.One + T.One;
            T depth = far - near;

            return new Mat4x4<T>(
                two / (right - left), T.Zero, T.Zero, T.Zero,
                T.Zero, two / (top - bottom), T.Zero, T.Zero,
                T.Zero, T.Zero, -T.One / depth, T.Zero,
                -(right + left) / (right - left),
                -(top + bottom) / (top - bottom),
                -near / depth, T.One);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CORE OPERATIONS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔄 Calculates the transposed inverse-state matrix where rows become columns.</summary>
        /// <returns>🔄 <i>The transposed matrix instance.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Mat4x4<T> Transpose()
            => new(
                M11, M21, M31, M41,
                M12, M22, M32, M42,
                M13, M23, M33, M43,
                M14, M24, M34, M44
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔍 Calculates the scalar determinant value of this 4×4 matrix.</summary>
        /// <returns>🔍 <i>The scalar matrix determinant.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T Determinant()
        {
            T num1  = M33 * M44 - M34 * M43;
            T num2  = M32 * M44 - M34 * M42;
            T num3  = M32 * M43 - M33 * M42;
            T num4  = M31 * M44 - M34 * M41;
            T num5  = M31 * M43 - M33 * M41;
            T num6  = M31 * M42 - M32 * M41;

            T num7  =  (M22 * num1 - M23 * num2 + M24 * num3);
            T num8  = -(M21 * num1 - M23 * num4 + M24 * num5);
            T num9  =  (M21 * num2 - M22 * num4 + M24 * num6);
            T num10 = -(M21 * num3 - M22 * num5 + M23 * num6);

            return M11 * num7 +
                   M12 * num8 +
                   M13 * num9 +
                   M14 * num10;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Calculates the inverse-state transformation matrix of this instance.
        /// </summary>
        /// <remarks>
        ///     ⚠️ Returns <see cref="Identity"/> if the matrix is singular and cannot be mathematically inverted (determinant value is zero).
        /// </remarks>
        /// <returns>🔄 <i>The inverted matrix result, or <see cref="Identity"/> on calculation failures.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Mat4x4<T> Invert()
        {
            T num1  = M33 * M44 - M34 * M43;
            T num2  = M32 * M44 - M34 * M42;
            T num3  = M32 * M43 - M33 * M42;
            T num4  = M31 * M44 - M34 * M41;
            T num5  = M31 * M43 - M33 * M41;
            T num6  = M31 * M42 - M32 * M41;

            T num7  =  (M22 * num1 - M23 * num2 + M24 * num3);
            T num8  = -(M21 * num1 - M23 * num4 + M24 * num5);
            T num9  =  (M21 * num2 - M22 * num4 + M24 * num6);
            T num10 = -(M21 * num3 - M22 * num5 + M23 * num6);

            T det = M11 * num7 +
                    M12 * num8 +
                    M13 * num9 +
                    M14 * num10;

            if (det <= MathConstants<T>.IntersectionEpsilon)
                return Identity;

            T invDet = T.One / det;

            T r11 = num7  * invDet;
            T r21 = num8  * invDet;
            T r31 = num9  * invDet;
            T r41 = num10 * invDet;

            T r12 = -(M12 * num1 - M13 * num2 + M14 * num3) * invDet;
            T r22 =  (M11 * num1 - M13 * num4 + M14 * num5) * invDet;
            T r32 = -(M11 * num2 - M12 * num4 + M14 * num6) * invDet;
            T r42 =  (M11 * num3 - M12 * num5 + M13 * num6) * invDet;

            T num11 = M23 * M44 - M24 * M43;
            T num12 = M22 * M44 - M24 * M42;
            T num13 = M22 * M43 - M23 * M42;
            T num14 = M21 * M44 - M24 * M41;
            T num15 = M21 * M43 - M23 * M41;
            T num16 = M21 * M42 - M22 * M41;

            T r13 =  (M12 * num11 - M13 * num12 + M14 * num13) * invDet;
            T r23 = -(M11 * num11 - M13 * num14 + M14 * num15) * invDet;
            T r33 =  (M11 * num12 - M12 * num14 + M14 * num16) * invDet;
            T r43 = -(M11 * num13 - M12 * num15 + M13 * num16) * invDet;

            T num17 = M23 * M34 - M24 * M33;
            T num18 = M22 * M34 - M24 * M32;
            T num19 = M22 * M33 - M23 * M32;
            T num20 = M21 * M34 - M24 * M31;
            T num21 = M21 * M33 - M23 * M31;
            T num22 = M21 * M32 - M22 * M31;

            T r14 = -(M12 * num17 - M13 * num18 + M14 * num19) * invDet;
            T r24 =  (M11 * num17 - M13 * num20 + M14 * num21) * invDet;
            T r34 = -(M11 * num18 - M12 * num20 + M14 * num22) * invDet;
            T r44 =  (M11 * num19 - M12 * num21 + M13 * num22) * invDet;

            return new Mat4x4<T>(
                r11, r12, r13, r14,
                r21, r22, r23, r24,
                r31, r32, r33, r34,
                r41, r42, r43, r44
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔄 Calculates the algebraic matrix multiplication product of two matrices, applying transformations sequentially.</summary>
        /// <param name="a">📦 <i>The first matrices transformed operand (applied first).</i></param>
        /// <param name="b">📦 <i>The second matrices transformed operand (applied second).</i></param>
        /// <returns>🔄 <i>The combined matrix multiplication product.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Mat4x4<T> Multiply(
            Mat4x4<T> a,
            Mat4x4<T> b
            )
            => new(
                a.M11 * b.M11 + a.M12 * b.M21 + a.M13 * b.M31 + a.M14 * b.M41,
                a.M11 * b.M12 + a.M12 * b.M22 + a.M13 * b.M32 + a.M14 * b.M42,
                a.M11 * b.M13 + a.M12 * b.M23 + a.M13 * b.M33 + a.M14 * b.M43,
                a.M11 * b.M14 + a.M12 * b.M24 + a.M13 * b.M34 + a.M14 * b.M44,

                a.M21 * b.M11 + a.M22 * b.M21 + a.M23 * b.M31 + a.M24 * b.M41,
                a.M21 * b.M12 + a.M22 * b.M22 + a.M23 * b.M32 + a.M24 * b.M42,
                a.M21 * b.M13 + a.M22 * b.M23 + a.M23 * b.M33 + a.M24 * b.M43,
                a.M21 * b.M14 + a.M22 * b.M24 + a.M23 * b.M34 + a.M24 * b.M44,

                a.M31 * b.M11 + a.M32 * b.M21 + a.M33 * b.M31 + a.M34 * b.M41,
                a.M31 * b.M12 + a.M32 * b.M22 + a.M33 * b.M32 + a.M34 * b.M42,
                a.M31 * b.M13 + a.M32 * b.M23 + a.M33 * b.M33 + a.M34 * b.M43,
                a.M31 * b.M14 + a.M32 * b.M24 + a.M33 * b.M34 + a.M34 * b.M44,

                a.M41 * b.M11 + a.M42 * b.M21 + a.M43 * b.M31 + a.M44 * b.M41,
                a.M41 * b.M12 + a.M42 * b.M22 + a.M43 * b.M32 + a.M44 * b.M42,
                a.M41 * b.M13 + a.M42 * b.M23 + a.M43 * b.M33 + a.M44 * b.M43,
                a.M41 * b.M14 + a.M42 * b.M24 + a.M43 * b.M34 + a.M44 * b.M44
        );

        // ════════════════════════════════════════════════════════════════════════════════
        // VECTOR TRANSFORMS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Transforms a three-dimensional spatial coordinate point component by this matrix (implicitly setting W = 1), applying perspective division.
        /// </summary>
        /// <param name="point">📦 <i>The three-dimensional spatial coordinate point to transform.</i></param>
        /// <returns>🔄 <i>The transformed three-dimensional spatial coordinate.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec3F<T> TransformPoint(Vec3F<T> point)
        {
            T x = point.X * M11 + point.Y * M21 + point.Z * M31 + M41;
            T y = point.X * M12 + point.Y * M22 + point.Z * M32 + M42;
            T z = point.X * M13 + point.Y * M23 + point.Z * M33 + M43;
            T w = point.X * M14 + point.Y * M24 + point.Z * M34 + M44;

            if (T.Abs(w - T.One) <= MathConstants<T>.Epsilon)
                return new Vec3F<T>(
                    x,
                    y,
                    z
            );

            if (T.Abs(w) <= MathConstants<T>.IntersectionEpsilon)
                return new Vec3F<T>(
                    x,
                    y,
                    z
            );

            return new Vec3F<T>(
                x / w,
                y / w,
                z / w
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Transforms a three-dimensional direction vector component by this matrix (implicitly setting W = 0), ignoring translation elements.
        /// </summary>
        /// <param name="direction">📦 <i>The direction vector to transform.</i></param>
        /// <returns>🔄 <i>The transformed direction vector.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec3F<T> TransformDirection(Vec3F<T> direction)
            => new(
                direction.X * M11 + direction.Y * M21 + direction.Z * M31,
                direction.X * M12 + direction.Y * M22 + direction.Z * M32,
                direction.X * M13 + direction.Y * M23 + direction.Z * M33
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Transforms a three-dimensional surface normal vector component by this matrix.
        /// </summary>
        /// <remarks>
        ///     ⚠️ To transform normals correctly under non-uniform scaling configurations, this matrix must represent the inverse-transpose of the original model matrix.
        /// </remarks>
        /// <param name="normal">🧭 <i>The three-dimensional surface normal vector to transform.</i></param>
        /// <returns>🔄 <i>The transformed normal vector.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec3F<T> TransformNormal(Vec3F<T> normal)
            => TransformDirection(normal);

        // ════════════════════════════════════════════════════════════════════════════════
        // OPERATORS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔄 Multiplies two matrices component-wise sequentially.</summary>
        /// <param name="a">📦 <i>The first matrix operand.</i></param>
        /// <param name="b">📦 <i>The second matrix operand.</i></param>
        /// <returns>🔄 <i>The multiplied matrix result.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Mat4x4<T> operator
            *  (Mat4x4<T> a, Mat4x4<T> b)
            => Multiply(
                a,
                b
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔄 Transforms a homogeneous 4D vector by a matrix.</summary>
        /// <param name="v">📦 <i>The homogeneous 4D vector operand.</i></param>
        /// <param name="m">📦 <i>The target transform matrix.</i></param>
        /// <returns>🔄 <i>The transformed heterogeneous output coordinate.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec4F<T> operator
            *  (Vec4F<T>  v, Mat4x4<T> m)
            => new(
                v.X * m.M11 + v.Y * m.M21 + v.Z * m.M31 + v.W * m.M41,
                v.X * m.M12 + v.Y * m.M22 + v.Z * m.M32 + v.W * m.M42,
                v.X * m.M13 + v.Y * m.M23 + v.Z * m.M33 + v.W * m.M43,
                v.X * m.M14 + v.Y * m.M24 + v.Z * m.M34 + v.W * m.M44
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚩 Evaluates component-wise equality between two matrix instances.</summary>
        /// <param name="a">📦 <i>First matrix to compare.</i></param>
        /// <param name="b">📦 <i>Second matrix to compare.</i></param>
        /// <returns>🚩 <i>True if all corresponding components match; otherwise false.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator
            == (Mat4x4<T> a, Mat4x4<T> b)
            => a.Equals(b);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚩 Evaluates component-wise inequality between two matrix instances.</summary>
        /// <param name="a">📦 <i>First matrix to compare.</i></param>
        /// <param name="b">📦 <i>Second matrix to compare.</i></param>
        /// <returns>🚩 <i>True if any corresponding components differ; otherwise false.</i></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator
            != (Mat4x4<T> a, Mat4x4<T> b)
            => !a.Equals(b);

        // ════════════════════════════════════════════════════════════════════════════════
        // EQUALITY / DIAGNOSTICS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚩 Evaluates equality against another matrix of the same numeric component type.</summary>
        /// <param name="other">📦 <i>Target matrix instance to compare.</i></param>
        /// <returns>🚩 <i>True if all corresponding components match; otherwise false.</i></returns>
        public bool Equals(Mat4x4<T> other)
            => M11 == other.M11 && M12 == other.M12 && M13 == other.M13 && M14 == other.M14
            && M21 == other.M21 && M22 == other.M22 && M23 == other.M23 && M24 == other.M24
            && M31 == other.M31 && M32 == other.M32 && M33 == other.M33 && M34 == other.M34
            && M41 == other.M41 && M42 == other.M42 && M43 == other.M43 && M44 == other.M44;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public override bool Equals(object? obj)
            => obj is Mat4x4<T> other
            && Equals(other);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public override int GetHashCode()
        {
            HashCode hc = new();

            hc.Add(M11);
            hc.Add(M12);
            hc.Add(M13);
            hc.Add(M14);

            hc.Add(M21);
            hc.Add(M22);
            hc.Add(M23);
            hc.Add(M24);

            hc.Add(M31);
            hc.Add(M32);
            hc.Add(M33);
            hc.Add(M34);

            hc.Add(M41);
            hc.Add(M42);
            hc.Add(M43);
            hc.Add(M44);

            return hc.ToHashCode();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public override string ToString()
            => $"[{M11}, {M12}, {M13}, {M14}]\n"
            +  $"[{M21}, {M22}, {M23}, {M24}]\n"
            +  $"[{M31}, {M32}, {M33}, {M34}]\n"
            +  $"[{M41}, {M42}, {M43}, {M44}]\n";
    }
}
