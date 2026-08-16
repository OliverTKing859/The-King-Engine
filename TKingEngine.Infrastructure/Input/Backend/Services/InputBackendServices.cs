using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Window.InputContext;

using TKingEngine.Infrastructure.Input.Backend.Context;
using TKingEngine.Infrastructure.Input.Backend.Resolver;

using TKingEngine.Internal.Input.Backend.Config;

namespace TKingEngine.Infrastructure.Input.Backend.Services
{
    /// <summary>
    ///     🧷 Concrete infrastructure implementation responsible for manufacturing input backend context and resolving services.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Serves as an operational factory entry point within the infrastructure layer boundary.
    ///         It encapsulates internal construction logic by packaging runtime dependencies into internal execution contexts.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="IInputBackendServices"/>
    ///         <seealso cref="InputBackendContext"/>
    ///         <seealso cref="InputBackendResolver"/>
    ///     </para>
    /// </remarks>
    internal sealed class InputBackendServices : IInputBackendServices
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // BACKEND SERVICE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Packages input parameters into an <see cref="InputBackendContext"/> and instantiates an <see cref="InputBackendResolver"/>.
        /// </remarks>
        /// <param name="windowInputContext">🪟 <i>Deferred native window input context instance.</i></param>
        /// <param name="deviceConfig">📦 <i>Hardware capability and activation settings.</i></param>
        /// <param name="logger">🖨️ <i>Diagnostic logging service instance.</i></param>
        /// <returns>A new <see cref="InputBackendResolver"/> configured with the created context. </returns>
        public IInputBackendResolver CreateResolver(
            IWindowInputContext windowInputContext,
            InputConfig         deviceConfig,
            ILogger             logger
            )
        {
            // ═══ Build input execution context
            var inputContext = new InputBackendContext(
                windowInputContext,
                deviceConfig,
                logger
            );

            // ═══ Create backend resolver bound to the execution context
            return new InputBackendResolver(
                inputContext,
                logger
            );
        }
    }
}
