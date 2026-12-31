using TKingEngine.API.Infrastructure.Logger;

using TKingEngine.Internal.Composition;
using TKingEngine.Internal.Input.Backend.Config;
using TKingEngine.Internal.Window.Context.InputContext;

using TKingEngine.Infrastructure.Input.Backend.Resolver;

namespace TKingEngine.Infrastructure.Input.Backend.Services
{
    /// <summary>
    ///     🤝 Factory service interface for composing input backend context parameters and constructing resolvers.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Provides an entry-point abstraction allowing higher-level modules to initialize input backend resolution systems
    ///         without binding directly to concrete context construction types.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="IInputBackendResolver"/>
    ///         <seealso cref="IWindowInputContext"/>
    ///         <seealso cref="InputConfig"/>
    ///     </para>
    /// </remarks>
    [ModuleContractPolicy("Engine", "Input")]
    public interface IInputBackendServices
    {
        /// <summary>
        ///     🏗️ Constructs a new <see cref="IInputBackendResolver"/> bound to an initialized execution context.
        /// </summary>
        /// <param name="windowInputContext">🪟 <i>Deferred provider handle for the native window input context.</i></param>
        /// <param name="deviceConfig">📦 <i>Configuration controlling enabled input device hardware types.</i></param>
        /// <param name="logger">🖨️ <i>Central diagnostic logging service provider.</i></param>
        /// <returns>Fully initialized <see cref="IInputBackendResolver"/> instance ready for backend resolution.</returns>
        IInputBackendResolver CreateResolver(
            IWindowInputContext windowInputContext,
            InputConfig         deviceConfig,
            ILogger             logger
            );
    }
}
