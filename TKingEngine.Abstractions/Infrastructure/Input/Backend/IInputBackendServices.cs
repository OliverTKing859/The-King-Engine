using TKingEngine.Abstractions.Composition;
using TKingEngine.Abstractions.Infrastructure.Input.Backend.Config;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Window.InputContext;

namespace TKingEngine.Abstractions.Infrastructure.Input.Backend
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
    ///         <seealso cref="InputDeviceConfig"/>
    ///     </para>
    /// </remarks>
    public interface IInputBackendServices : IService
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
            InputDeviceConfig   deviceConfig,
            ILogger             logger
        );
    }
}
