using TKingEngine.Abstractions.Infrastructure.Cursor.API.SilkNet.Settings;
using TKingEngine.Abstractions.Infrastructure.Cursor.Backend.Settings;

namespace TKingEngine.Abstractions.Infrastructure.Cursor.Backend
{
    /// <summary>
    ///     ⚙️ Resolves a concrete cursor backend from abstract cursor settings.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Maps <see cref="CursorBackendSettings"/> directly to a concrete
    ///         <see cref="ICursorBackend"/> — no factory layer in between.
    ///     </para>
    ///
    ///     <para>
    ///         Layer: <c>TKingEngine.Abstractions</c> (infrastructure seam).
    ///     </para>
    /// </remarks>
    public interface ICursorBackendResolver
    {
        /// <summary>
        ///     🧠 Resolves and constructs a concrete <see cref="ICursorBackend"/>
        ///     matching the provided <paramref name="settings"/>.
        /// </summary>
        /// <param name="settings">Cursor backend configuration.</param>
        /// <returns>Fully constructed cursor backend instance.</returns>
        ICursorBackend Resolve(
            CursorBackendSettings settings
        );
    }
}
