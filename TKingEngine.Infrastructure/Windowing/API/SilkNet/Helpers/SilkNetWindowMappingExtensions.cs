using TKingEngine.Abstractions.Core.Mathematics;

using S = Silk.NET.Maths;

namespace TKingEngine.Infrastructure.Windowing.API.SilkNet.Helpers
{
    /// <summary>
    ///     🧭 Provides conversion extensions between the engine's
    ///     independent <see cref="Vec2D{T}"/> math type and the native
    ///     vector struct required by Silk.NET's windowing API
    ///     (<c>Silk.NET.Windowing</c>).
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         ⚠️ This adapter exists ONLY because Silk.NET's windowing
    ///         surface (<c>IWindow.Size</c>, <c>IWindow.Position</c>,
    ///         <c>WindowOptions.Size</c>) is typed against
    ///         <c>Silk.NET.Maths.Vector2D&lt;T&gt;</c>. It is NOT a
    ///         reintroduction of Silk.NET.Maths as the engine's math
    ///         library — the engine's own <see cref="Vec2D{T}"/>
    ///         remains the single source of truth everywhere else.
    ///     </para>
    ///     <para>
    ///         This class must stay confined to the
    ///         <c>Infrastructure.Windowing.API.SilkNet</c> boundary and
    ///         must never be referenced from Core or Abstractions.
    ///     </para>
    /// </remarks>
    internal static class SilkNetWindowMappingExtensions
    {
        /// <summary>🔄 Converts an engine <see cref="Vec2D{T}"/> to Silk.NET's native vector type.</summary>
        public static S.Vector2D<int> ToSilk(this Vec2D<int> v)
            => new S.Vector2D<int>(v.X, v.Y);

        /// <summary>🔄 Converts Silk.NET's native vector type to an engine <see cref="Vec2D{T}"/>.</summary>
        public static Vec2D<int> ToAbstraction(this S.Vector2D<int> v)
            => new Vec2D<int>(v.X, v.Y);
    }
}
