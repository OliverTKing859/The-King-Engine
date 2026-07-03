using TKingEngine.Abstractions.Infrastructure.Windowing.Backend.Config;
using TKingEngine.Abstractions.Infrastructure.Windowing.Backend.Settings;

namespace TKingEngine.Abstractions.Infrastructure.Windowing.Backend
{
    /// <summary>
    ///     ⚙️ Resolves a concrete window backend from abstract window settings.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Maps <see cref="WindowBackendSettings"/> directly to a concrete
    ///         <see cref="IWindowBackend"/> — no factory layer in between.
    ///     </para>
    ///
    ///     <para>
    ///         Layer: <c>TKingEngine.Abstractions</c> (infrastructure seam).
    ///     </para>
    /// </remarks>
    public interface IWindowBackendResolver
    {
        /// <summary>
        ///     🧠 Resolves and constructs a concrete <see cref="IWindowBackend"/>
        ///     matching the provided <paramref name="settings"/>.
        /// </summary>
        /// <param name="settings">Window backend configuration.</param>
        /// <returns>Fully constructed window backend instance.</returns>
        IWindowBackend Resolve(
            WindowBackendSettings settings,
            WindowConfig          config
        );
    }
}
