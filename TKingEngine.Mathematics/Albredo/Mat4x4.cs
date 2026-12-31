using System.Runtime.InteropServices;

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
            float m11,
            float m12,
            float m13,
            float m14,
            float m21,
            float m22,
            float m23,
            float m24,
            float m31,
            float m32,
            float m33,
            float m34,
            float m41,
            float m42,
            float m43,
            float m44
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
}
