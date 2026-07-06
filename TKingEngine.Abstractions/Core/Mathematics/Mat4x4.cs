using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace TKingEngine.Abstractions.Core.Mathematics
{
    // ════════════════════════════════════════════════════════════
    // MATRIX 4X4 (GPU LAYOUT)
    // ════════════════════════════════════════════════════════════
    /// <summary>
    ///     📦 Represents a 4×4 matrix using 32-bit floating-point
    ///     components for GPU memory layouts (uniform buffers, push
    ///     constants).
    /// </summary>
    /// <remarks>
    ///     ⚠️ This type is a flat data container for GPU transport
    ///     only. Use <see cref="Mat4x4{T}"/> for all CPU-side math.
    /// </remarks>
    [StructLayout(LayoutKind.Sequential)]
    public struct Mat4x4
    {/// <summary>📦 The M11 component.</summary>
        public float M11;
        /// <summary>📦 The M12 component.</summary>
        public float M12;
        /// <summary>📦 The M13 component.</summary>
        public float M13;
        /// <summary>📦 The M14 component.</summary>
        public float M14;

        /// <summary>📦 The M21 component.</summary>
        public float M21;
        /// <summary>📦 The M22 component.</summary>
        public float M22;
        /// <summary>📦 The M23 component.</summary>
        public float M23;
        /// <summary>📦 The M24 component.</summary>
        public float M24;

        /// <summary>📦 The M31 component.</summary>
        public float M31;
        /// <summary>📦 The M32 component.</summary>
        public float M32;
        /// <summary>📦 The M33 component.</summary>
        public float M33;
        /// <summary>📦 The M34 component.</summary>
        public float M34;

        /// <summary>📦 The M41 component.</summary>
        public float M41;
        /// <summary>📦 The M42 component.</summary>
        public float M42;
        /// <summary>📦 The M43 component.</summary>
        public float M43;
        /// <summary>📦 The M44 component.</summary>
        public float M44;

        // ════════════════════════════════════════════════════════════
        // CONSTRUTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>🚀 Initializes a new instance of the struct.</summary>
        public Mat4x4(
            float m11,float m12, float m13, float m14,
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

    // ════════════════════════════════════════════════════════════
    // MATRIX 4X4 (GENERIC / CPU MATH)
    // ════════════════════════════════════════════════════════════
    /// <summary>
    ///     📦 Represents an immutable 4×4 matrix used for
    ///     three-dimensional transformations.
    /// </summary>
    /// <typeparam name="T">
    ///     The floating-point component type implementing
    ///     <see cref="IFloatingPointIeee754{TSelf}"/>.
    /// </typeparam>
    /// <remarks>
    ///     <para>
    ///         ⚠️ <b>Convention.</b> This type uses <b>row-vector</b>
    ///         multiplication (<c>v' = v · M</c>, vector on the left)
    ///         with <b>row-major</b> storage — translation lives in
    ///         <see cref="M41"/>/<see cref="M42"/>/<see cref="M43"/>.
    ///         This matches System.Numerics/MonoGame-style engines but
    ///         is the <i>opposite</i> of raw GLSL's default
    ///         column-vector convention (<c>M * v</c>). When uploading
    ///         to a Vulkan/GLSL uniform, either transpose this matrix
    ///         first or declare the uniform block with
    ///         <c>layout(row_major)</c> in the shader.
    ///     </para>
    ///     <para>
    ///         ⚠️ <see cref="CreatePerspective"/> and
    ///         <see cref="CreateLookAt"/> assume a right-handed
    ///         coordinate system and a 0..1 depth range (Vulkan/D3D
    ///         style, not OpenGL's -1..1). Vulkan's clip-space Y axis
    ///         also points in the opposite direction from what this
    ///         matrix assumes — this is conventionally corrected via a
    ///         negative-height viewport (<c>VK_KHR_maintenance1</c>)
    ///         rather than baked into the projection matrix. Verify
    ///         empirically once your pipeline is wired up; matrix
    ///         conventions are one of the easiest things to get subtly
    ///         wrong and the fastest to verify by rendering a triangle.
    ///     </para>
    /// </remarks>
    public readonly struct Mat4x4<T> :
        IEquatable<Mat4x4<T>>
        where T :
        IFloatingPointIeee754<T>
    {
        /// <summary>📦 The M11 component.</summary>
        public readonly T M11;
        /// <summary>📦 The M12 component.</summary>
        public readonly T M12;
        /// <summary>📦 The M13 component.</summary>
        public readonly T M13;
        /// <summary>📦 The M14 component.</summary>
        public readonly T M14;

        /// <summary>📦 The M21 component.</summary>
        public readonly T M21;
        /// <summary>📦 The M22 component.</summary>
        public readonly T M22;
        /// <summary>📦 The M23 component.</summary>
        public readonly T M23;
        /// <summary>📦 The M24 component.</summary>
        public readonly T M24;

        /// <summary>📦 The M31 component.</summary>
        public readonly T M31;
        /// <summary>📦 The M32 component.</summary>
        public readonly T M32;
        /// <summary>📦 The M33 component.</summary>
        public readonly T M33;
        /// <summary>📦 The M34 component.</summary>
        public readonly T M34;

        /// <summary>📦 The M41 component.</summary>
        public readonly T M41;
        /// <summary>📦 The M42 component.</summary>
        public readonly T M42;
        /// <summary>📦 The M43 component.</summary>
        public readonly T M43;
        /// <summary>📦 The M44 component.</summary>
        public readonly T M44;

        // ════════════════════════════════════════════════════════════
        // CONSTRUTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>🚀 Initializes a new instance of the <see cref="Mat4x4{T}"/> struct.</summary>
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

        // ════════════════════════════════════════════════════════════
        /// <summary>📄 Gets the element at the given zero-based row and column.</summary>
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

        // ════════════════════════════════════════════════════════════
        // STATIC CONSTANTS
        // ════════════════════════════════════════════════════════════
        /// <summary>🚀 The identity matrix — represents "no transformation".</summary>
        public static Mat4x4<T> Identity
            => new(
                T.One,  T.Zero, T.Zero, T.Zero,
                T.Zero, T.One,  T.Zero, T.Zero,
                T.Zero, T.Zero, T.One,  T.Zero,
                T.Zero, T.Zero, T.Zero, T.One
        );

        // ════════════════════════════════════════════════════════════
        // FACTORY METHODS — BASIC TRANSFORMS
        // ════════════════════════════════════════════════════════════
        /// <summary>🏗️ Creates a translation matrix.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Mat4x4<T> CreateTranslation(
            Vec3D<T> translation
            )
            => new(
                T.One,         T.Zero,        T.Zero,        T.Zero,
                T.Zero,        T.One,         T.Zero,        T.Zero,
                T.Zero,        T.Zero,        T.One,         T.Zero,
                translation.X, translation.Y, translation.Z, T.One
        );

        // ════════════════════════════════════════════════════════════
        /// <summary>🏗️ Creates a non-uniform scale matrix.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Mat4x4<T> CreateScale(
            Vec3D<T> scale
            )
            => new(
                scale.X, T.Zero,  T.Zero,  T.Zero,
                T.Zero,  scale.Y, T.Zero,  T.Zero,
                T.Zero,  T.Zero,  scale.Z, T.Zero,
                T.Zero,  T.Zero,  T.Zero,  T.One
        );

        // ════════════════════════════════════════════════════════════
        /// <summary>🏗️ Creates a uniform scale matrix.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Mat4x4<T> CreateScale(
            T scale
            )
            => CreateScale(new Vec3D<T>(
                scale,
                scale,
                scale
            )
        );

        // ════════════════════════════════════════════════════════════
        /// <summary>🏗️ Creates a rotation matrix around the X-axis.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Mat4x4<T> CreateRotationX(
            T angleRadians
            )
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

        // ════════════════════════════════════════════════════════════
        /// <summary>🏗️ Creates a rotation matrix around the Y-axis.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Mat4x4<T> CreateRotationY(
            T angleRadians
            )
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

        // ════════════════════════════════════════════════════════════
        /// <summary>🏗️ Creates a rotation matrix around the Z-axis.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Mat4x4<T> CreateRotationZ(
            T angleRadians
            )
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

        // ════════════════════════════════════════════════════════════
        /// <summary>🏗️ Creates a rotation matrix from a <see cref="Quat{T}"/>.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Mat4x4<T> CreateFromQuaternion(
            Quat<T> q
            )
        {
            T two = T.One + T.One;

            T xx = q.X * q.X, yy = q.Y * q.Y, zz = q.Z * q.Z;
            T xy = q.X * q.Y, xz = q.X * q.Z, yz = q.Y * q.Z;
            T wx = q.W * q.X, wy = q.W * q.Y, wz = q.W * q.Z;

            return new Mat4x4<T>(
                T.One - two * (yy + zz), two * (xy + wz),         two * (xz - wy),         T.Zero,
                two * (xy - wz),         T.One - two * (xx + zz), two * (yz + wx),         T.Zero,
                two * (xz + wy),         two * (yz - wx),         T.One - two * (xx - yy), T.Zero,
                T.Zero,                  T.Zero,                  T.Zero,                  T.One
            );
        }

        // ════════════════════════════════════════════════════════════
        // FACTORY METHODS — CAMERA
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🏗️ 🧭 Creates a right-handed view matrix looking from
        ///     <paramref name="eye"/> toward <paramref name="target"/>.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Mat4x4<T> CreateLooAt(
            Vec3D<T> eye,
            Vec3D<T> target,
            Vec3D<T> up
            )
        {
            Vec3D<T> zAxis = eye.Sub(target).Normalize();   // ═══ backward
            Vec3D<T> xAxis = up.Cross(zAxis).Normalize();   // ═══ right
            Vec3D<T> yAxis = zAxis.Cross(xAxis);            // ═══ up (re-orthogonalized)

            return new Mat4x4<T>(
                 xAxis.X,         yAxis.X,         zAxis.X,        T.Zero,
                 xAxis.Y,         yAxis.Y,         zAxis.Y,        T.Zero,
                 xAxis.Z,         yAxis.Z,         zAxis.Z,        T.Zero,
                -xAxis.Dot(eye), -yAxis.Dot(eye), -zAxis.Dot(eye), T.One
            );
        }

        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🏗️ 🧭 Creates a right-handed perspective projection matrix
        ///     with a 0..1 depth range.
        /// </summary>
        /// <param name="fovYRadians">Vertical field of view, in radians.</param>
        /// <param name="aspectRatio">Viewport width divided by height.</param>
        /// <param name="near">Distance to the near clip plane. Must be positive.</param>
        /// <param name="far">Distance to the far clip plane. Must be greater than <paramref name="near"/>.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Mat4x4<T> CreatePerspective(
            T fovYRadians,
            T aspectRatio,
            T near,
            T far
            )
        {
            T two    = T.One  + T.One;
            T yScale = T.One  / T.Tan(fovYRadians / two);
            T xScale = yScale / aspectRatio;
            T zRange = far    / (near             / far);

            return new Mat4x4<T>(
                xScale, T.Zero, T.Zero,         T.Zero,
                T.Zero, yScale, T.Zero,         T.Zero,
                T.Zero, T.Zero, zRange,        -T.One,
                T.Zero, T.Zero, near * zRange,  T.Zero
            );
        }

        // ════════════════════════════════════════════════════════════
        // CORE OPERATIONS
        // ════════════════════════════════════════════════════════════
        /// <summary>🔄 Returns the transpose of this matrix (rows become columns).</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Mat4x4<T> Transpose()
            => new(
                M11, M21, M31, M41,
                M12, M22, M32, M42,
                M13, M23, M33, M43,
                M14, M24, M34, M44
        );

        // ════════════════════════════════════════════════════════════
        /// <summary>🔍 Computes the determinant of this matrix.</summary>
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

        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Returns the inverse of this matrix.
        /// </summary>
        /// <remarks>⚠️ Returns <see cref="Identity"/> if the matrix is singular (determinant is zero).</remarks>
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

            if (det == T.Zero)
                return Identity;

            T invDet = T.One / det;

            T r11 = num7  * invDet;
            T r21 = num8  * invDet;
            T r31 = num9  * invDet;
            T r41 = num10 * invDet;

            T r12 = -(M12 * num1 - M13 * num2 + M14 * num3) * invDet;
            T r22 =  (M11 * num1 - M13 * num4 + M14 * num5) * invDet;
            T r32 = -(M11 * num2 - M12 * num4 + M14 * num6) * invDet;
            T r42 =  (M11 * num3 - M12 * num5 + M13 * num3) * invDet;

            T num11 = M23 * M44 - M24 * M43;
            T num12 = M22 * M44 - M24 * M42;
            T num13 = M22 * M43 - M23 * M42;
            T num14 = M21 * M44 - M24 * M41;
            T num15 = M21 * M43 - M23 * M41;
            T num16 = M21 * M42 - M22 * M41;

            T r13 =  (M12 * num11 - M13 * num12 * M14 * num13) * invDet;
            T r23 = -(M11 * num11 - M13 * num14 * M14 * num15) * invDet;
            T r33 =  (M11 * num12 - M12 * num14 * M14 * num16) * invDet;
            T r43 = -(M11 * num13 - M12 * num15 * M13 * num16) * invDet;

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

        // ════════════════════════════════════════════════════════════
        /// <summary>🔄 Multiplies two matrices, applying <paramref name="a"/> first, then <paramref name="b"/>.</summary>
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

        // ════════════════════════════════════════════════════════════
        // VECTOR TRANSFORMS
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Transforms a 3D point (implicit W = 1), applying the
        ///     perspective divide if <paramref name="point"/> maps to
        ///     a non-1 W after transformation.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec3D<T> TransformPoint(
            Vec3D<T> point
            )
        {
            T x = point.X * M11 + point.Y * M21 + point.Z * M31 + M41;
            T y = point.X * M12 + point.Y * M22 + point.Z * M32 + M42;
            T z = point.X * M13 + point.Y * M23 + point.Z * M33 + M43;
            T w = point.X * M14 + point.Y * M24 + point.Z * M34 + M44;

            if (w == T.One || w == T.Zero)
                return new Vec3D<T>(
                    x,
                    y,
                    z
                );

            return new Vec3D<T>(
                x / w,
                y / w,
                z / w
            );
        }

        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Transforms a direction vector (implicit W = 0) —
        ///     ignores translation. Use for direction/velocity vectors,
        ///     not positions.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec3D<T> TransformDirection(
            Vec3D<T> direction
            )
            => new(
                direction.X * M11 + direction.Y * M21 + direction.Z * M31,
                direction.X * M12 + direction.Y * M22 + direction.Z * M32,
                direction.X * M13 + direction.Y * M23 + direction.Z * M33
        );

        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Transforms a surface normal.
        /// </summary>
        /// <remarks>
        ///     ⚠️ Mathematically correct only if <c>this</c> is already
        ///     the inverse-transpose of the model matrix — normals do
        ///     not transform the same way as positions/directions
        ///     under non-uniform scale. Compute
        ///     <c>modelMatrix.Invert().Transpose()</c> once per model
        ///     matrix change and call this method on that result.
        /// </remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec3D<T> TransformNormal(Vec3D<T> normal)
            => TransformDirection(normal);

        // ════════════════════════════════════════════════════════════
        // OPERATORS
        // ════════════════════════════════════════════════════════════
        /// <summary>🔄 Multiplies two matrices (see <see cref="Multiply"/>).</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Mat4x4<T> operator *(
            Mat4x4<T> a,
            Mat4x4<T> b
            )
            => Multiply(
                a,
                b
        );

        // ════════════════════════════════════════════════════════════
        /// <summary>🔄 Transforms a homogeneous 4D vector by this matrix.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vec4D<T> operator *(
            Vec4D<T>  v,
            Mat4x4<T> m
            )
            => new(
                v.X * m.M11 + v.Y * m.M21 + v.Z * m.M31 + v.W * m.M41,
                v.X * m.M12 + v.Y * m.M22 + v.Z * m.M32 + v.W * m.M42,
                v.X * m.M13 + v.Y * m.M23 + v.Z * m.M33 + v.W * m.M43,
                v.X * m.M14 + v.Y * m.M24 + v.Z * m.M34 + v.W * m.M44
        );

        // ════════════════════════════════════════════════════════════
        /// <summary>✅ Determines whether two matrices are equal.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator ==(
            Mat4x4<T> a,
            Mat4x4<T> b
            )
            => a.Equals(b);

        // ════════════════════════════════════════════════════════════
        /// <summary>✅ Determines whether two matrices are not equal.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator !=(
            Mat4x4<T> a,
            Mat4x4<T> b
            )
            => !a.Equals(b);

        // ════════════════════════════════════════════════════════════
        // EQUALITY / DIAGNOSTICS
        // ════════════════════════════════════════════════════════════
        /// <summary>✅ Determines whether this matrix equals another.</summary>
        public bool Equals(
            Mat4x4<T> other
            )
            => M11 == other.M11 && M12 == other.M12 && M13 == other.M13 && M14 == other.M14
            && M21 == other.M21 && M22 == other.M22 && M23 == other.M23 && M24 == other.M24
            && M31 == other.M31 && M32 == other.M32 && M33 == other.M33 && M34 == other.M34
            && M41 == other.M41 && M42 == other.M42 && M43 == other.M43 && M44 == other.M44;

        // ════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public override bool Equals(
            object? obj
            )
            => obj is Mat4x4<T> other
            && Equals(other);

        // ════════════════════════════════════════════════════════════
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

        // ════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public override string ToString()
            => $"[{M11}, {M12}, {M13}, {M14}]\n"
            + $"[{M21}, {M22}, {M23}, {M24}]\n"
            + $"[{M31}, {M32}, {M33}, {M34}]\n"
            + $"[{M41}, {M42}, {M43}, {M44}]\n";
    }
}
