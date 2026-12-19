using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace TKingEngine.Mathematics.Albredo.Vector3
{
    /// <summary>
    ///     📋 <b>Sequential 3D float vector layout</b> designed for native GPU buffer packing and vertex attribute transport.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         This value type guarantees a contiguous sequential byte arrangement (<c>x, y, z</c>) matching standard 32-bit floating-point GPU vertex formats.
    ///     </para>
    ///     <para>
    ///         It is explicitly tailored as an interop data structure for native graphics APIs rather than CPU gameplay calculations.
    ///     </para>
    ///     <para>
    ///         ⚠️ Dedicated to GPU data transport. For generic CPU-side vector algebra, use <see cref="Vec3F{T}, <see cref="Vec3I{T}"/>.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="Vec3F{T}"/>
    ///         <seealso cref="Vec3I{T}"/>
    ///     </para>
    /// </remarks>
    [StructLayout(LayoutKind.Sequential)]
    public struct Vec3
    {
        /// <summary>📦 The X Component - Horizontal position component value.</summary>
        public float X;
        /// <summary>📦 The Y Component - Vertical position component value.</summary>
        public float Y;
        /// <summary>📦 The Z Component - Depth position component value.</summary>
        public float Z;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="Vec3"/> struct with specified component values.
        /// </summary>
        /// <param name="x">📦 <i>Initial X horizontal vector component value.</i></param>
        /// <param name="y">📦 <i>Initial Y vertical vector component value.</i></param>
        /// <param name="z">📦 <i>Initial Z depth vector component value.</i></param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec3(
            float x,
            float y,
            float z
            )
        {
            X = x;
            Y = y;
            Z = z;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚀 Gets a vector instance with all components set to zero.</summary>
        public static Vec3 Zero
            => new(
                0f,
                0f,
                0f
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚀 Gets a vector instance with all components set to one.</summary>
        public static Vec3 One
            => new(
                1f,
                1f,
                1f
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public override readonly string ToString()
            => $"({X}, {Y}, {Z})";
    }

}
