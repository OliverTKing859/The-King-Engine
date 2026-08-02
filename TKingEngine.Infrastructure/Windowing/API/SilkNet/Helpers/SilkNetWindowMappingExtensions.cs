using TKingEngine.Mathematics.Albredo;

using S = Silk.NET.Maths;

namespace TKingEngine.Infrastructure.Windowing.API.SilkNet.Helpers
{
    /// <summary>
    ///     👋 Lightweight mapping helper for converting between engine math vectors and Silk.NET native vectors.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         🛠️ Provides bi-directional mapping extensions between the engine's internal math representation 
    ///         <see cref="Vec2D{T}"/> and Silk.NET's native <c>Silk.NET.Maths.Vector2D&lt;T&gt;</c>.
    ///     </para>
    ///     <para>
    ///         ⚠️ <i>Architecture Boundaries:</i>
    ///         This mapping layer is strictly confined to the <c>Infrastructure.Windowing.API.SilkNet</c> namespace.
    ///         It exists purely to adapt to Silk.NET's public API surface without leaking external math types into engine Core or Abstractions.
    ///     </para>
    /// </remarks>
    internal static class SilkNetWindowMappingExtensions
    {
        /// <summary>
        ///     👋 Converts an engine <see cref="Vec2D{T}"/> vector into a Silk.NET native vector.
        /// </summary>
        /// <param name="v">🧮 <i>The engine 2D vector instance to convert.</i></param>
        /// <returns>Native vector representation used by Silk.NET APIs.</returns>
        public static S.Vector2D<int> ToSilk(this Vec2D<int> v)
            => new S.Vector2D<int>(v.X, v.Y);

        /// <summary>
        ///     👋 Converts a Silk.NET native vector into an engine <see cref="Vec2D{T}"/> vector.
        /// </summary>
        /// <param name="v">🧮 <i>The native Silk.NET vector instance to convert.</i></param>
        /// <returns>Engine math 2D vector instance.</returns>
        public static Vec2D<int> ToAbstraction(this S.Vector2D<int> v)
            => new Vec2D<int>(v.X, v.Y);
    }
}
