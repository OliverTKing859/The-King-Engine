using TKingEngine.Abstractions.Infrastructure.Windowing.Backend.Config;
using TKingEngine.Abstractions.Infrastructure.Windowing.Backend.Settings;

namespace TKingEngine.Abstractions.Infrastructure.Windowing.Backend
{
    /// <summary>
    ///     🤝 Contract for resolving concrete window backend instances from abstract settings.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Defines the resolution mechanism to map abstract <see cref="WindowBackendSettings"/>
    ///         directly to a concrete <see cref="IWindowBackend"/> implementation.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="WindowBackendSettings"/>
    ///         <seealso cref="WindowConfig"/>
    ///         <seealso cref="IWindowBackend"/>
    ///     </para>
    /// </remarks>
    public interface IWindowBackendResolver
    {
        /// <summary>
        ///     🛠️ Resolves and instantiates an <see cref="IWindowBackend"/> matching the provided settings.
        /// </summary>
        /// <param name="settings">🛠️ <i>Abstract window backend settings specifying the concrete target type.</i></param>
        /// <param name="config">🪟 <i>Backend-independent configuration parameters for the window instance.</i></param>
        /// <returns>🛠️ <i>A newly constructed window backend instance.</i></returns>
        IWindowBackend Resolve(
            WindowBackendSettings settings,
            WindowConfig          config
        );
    }
}
