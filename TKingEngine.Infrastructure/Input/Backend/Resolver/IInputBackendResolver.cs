using TKingEngine.Internal.Input.Backend;
using TKingEngine.Internal.Input.Backend.Settings;

namespace TKingEngine.Infrastructure.Input.Backend.Resolver
{
    /// <summary>
    ///     🤝 Contract for resolving concrete input backend drivers based on abstract backend configuration settings.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Serves as the central architectural composition seam between higher-level module layers and low-level engine
    ///         infrastructure subsystems.
    ///     </para>
    ///
    ///     <para>
    ///         Implementations analyze abstract configuration objects to dynamically map and construct appropriate low-level
    ///         hardware abstraction backends without exposing backend-specific instantiation details.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="IInputBackend"/>
    ///         <seealso cref="InputSettings"/>
    ///     </para>
    /// </remarks>
    internal interface IInputBackendResolver
    {
        /// <summary>
        ///     🛠️ Resolves an <see cref="IInputBackend"/> matching the provided backend settings.
        /// </summary>
        /// <param name="settings">📦 <i>Abstract input backend configuration settings.</i></param>
        /// <returns>Resolved concrete input backend implementation instance.</returns>
        IInputBackend Resolve(InputSettings settings);
    }
}
