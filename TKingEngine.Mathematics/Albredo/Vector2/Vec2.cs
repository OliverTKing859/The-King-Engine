using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace TKingEngine.Mathematics.Albredo.Vector2
{
    // ════════════════════════════════════════════════════════════════════════════════
    // VECTOR 2D (GPU LAYOUT)
    // ════════════════════════════════════════════════════════════════════════════════
    /// <summary>
    ///     📋 <b>Sequential 2D float vector layout</b> designed for native GPU buffer packing and vertex attribute transport.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         This value type guarantees a contiguous sequential byte arrangement (<c>x, y</c>) matching standard 32-bit floating-point GPU vertex formats.
    ///     </para>
    ///     <para>
    ///         It is explicitly tailored as an interop data structure for native graphics APIs rather than CPU gameplay calculations.
    ///     </para>
    ///     <para>
    ///         ⚠️ Dedicated to GPU data transport. For generic CPU-side vector algebra, use <see cref="Vec2F{T}, <see cref="Vec2I{T}"/>.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="Vec2F{T}"/>
    ///     </para>
    /// </remarks>
    [StructLayout(LayoutKind.Sequential)]
    public struct Vec2
    {
        /// <summary>📦 The X Component - Horizontal position component value.</summary>
        public float X;
        /// <summary>📦 The Y Component - Vertical position component value.</summary>
        public float Y;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="Vec2"/> struct with specified component values.
        /// </summary>
        /// <param name="x">📦 <i>Initial X horizontal vector component value.</i></param>
        /// <param name="y">📦 <i>Initial Y vertical vector component value.</i></param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vec2(
            float x,
            float y
            )
        {
            X = x;
            Y = y;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚀 Gets a vector instance with both components set to zero.</summary>
        public static Vec2 Zero
            => new(
                0f,
                0f
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚀 Gets a vector instance with both components set to one.</summary>
        public static Vec2 One
            => new(
                1f,
                1f
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public override readonly string ToString()
            => $"({X}, {Y})";
    }
}
