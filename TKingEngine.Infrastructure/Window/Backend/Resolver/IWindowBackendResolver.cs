using TKingEngine.Internal.Window.Config;
using TKingEngine.Internal.Window.Settings;
using TKingEngine.API.Module.Window;

namespace TKingEngine.Infrastructure.Window.Backend.Resolver
{
    /// <summary>
    ///     🤝 Defines the contract for resolving concrete window backend instances from window settings.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         ⚙️ Implementations translate a concrete <see cref="WindowSettings"/> type
    ///         into the corresponding <see cref="IWindowBackend"/> implementation.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="WindowSettings"/>
    ///         <seealso cref="WindowConfig"/>
    ///         <seealso cref="IWindowBackend"/>
    ///     </para>
    /// </remarks>
    internal interface IWindowBackendResolver
    {
        /// <summary>
        ///     🛠️ Resolves a concrete window backend for the specified settings.
        /// </summary>
        /// <param name="settings">📦 Window backend settings used to determine the concrete backend implementation.</param>
        /// <param name="config">🪟 Backend-independent configuration used to construct the window backend.</param>
        /// <returns>
        ///     🛠️ A newly constructed window backend matching the provided settings.
        /// </returns>
        IWindowBackend Resolve(
            WindowId       id,
            WindowSettings settings,
            WindowConfig   config
        );
    }
}
