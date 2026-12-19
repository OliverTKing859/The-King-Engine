using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace TKingEngine.Mathematics.Albredo.Vector4
{
    /// <summary>
    ///     📋 Sequential 4D vector layout using 32-bit floating-point components, optimized for GPU memory buffers.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         This structure follows a strict sequential memory layout to ensure predictable alignment
    ///         and direct interoperability when transferring data to native graphics APIs and shader uniforms.
    ///     </para>
    ///     <para>
    ///         ⚠️ Intended exclusively for <b>GPU data transport</b> and memory layout mapping.
    ///         For general gameplay, physics, and CPU-side mathematics, use <see cref="Vec4F{T}, <see cref="Vec4I{T}"/>.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="Vec4F{T}"/>
    ///         <seealso cref="Vec4I{T}"/>
    ///     </para>
    /// </remarks>
    [StructLayout(LayoutKind.Sequential)]
    public struct Vec4
    {
        /// <summary>📦 The X Component - Horizontal position component value.</summary>
        public float X;
        /// <summary>📦 The Y Component - Vertical position component value.</summary>
        public float Y;
        /// <summary>📦 The Z Component - Depth position component value.</summary>
        public float Z;
        /// <summary>📦 The W Component - Width position component value.</summary>
        public float W;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="Vec4"/> struct with specified component values.
        /// </summary>
        /// <param name="x">📦 <i>Initial X horizontal vector component value.</i></param>
        /// <param name="y">📦 <i>Initial Y vertical vector component value.</i></param>
        /// <param name="z">📦 <i>Initial Z depth vector component value.</i></param>
        /// <param name="w">📦 <i>Initial W width vector component value.</i></param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec4(
            float x,
            float y,
            float z,
            float w
            )
        {
            X = x;
            Y = y;
            Z = z;
            W = w;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚀 Gets a vector instance with all components set to zero.</summary>
        public static Vec4 Zero
            => new(
                0f,
                0f,
                0f,
                0f
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚀 Gets a vector instance with all components set to one.</summary>
        public static Vec4 One
            => new(
                1f,
                1f,
                1f,
                1f
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public override readonly string ToString()
            => $"({X}, {Y}, {Z}, {W})";
    }

}
