using System;
using TKingEngine.API.Infrastructure.Logger;

using TKingEngine.Infrastructure.Input.Backend.Context;
using TKingEngine.Infrastructure.Input.Backend.Resolver;

using TKingEngine.Internal.Input.Backend.Config;
using TKingEngine.Internal.Window.Context.InputContext;

namespace TKingEngine.Infrastructure.Input.Backend.Services
{
    /// <summary>
    ///     🧷 Concrete infrastructure service responsible for creating input backend resolver instances
    ///     and assembling their required construction context.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         🏗️ Acts as an infrastructure-layer factory entry point that combines the supplied
    ///         runtime dependencies into an <see cref="InputBackendContext"/> before creating
    ///         the corresponding <see cref="InputBackendResolver"/>.
    ///     </para>
    ///
    ///     <para>
    ///         The service encapsulates the construction of the internal backend context and
    ///         resolver, keeping their dependency assembly within the infrastructure layer.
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
        ///     🧷 Creates the internal <see cref="InputBackendContext"/> from the supplied
        ///     runtime dependencies and uses it to construct an <see cref="InputBackendResolver"/>.
        /// </remarks>
        /// <param name="windowInputContext">🪟 <i>Native window input context supplied to the backend construction context.</i></param>
        /// <param name="deviceConfig">📦 <i>Input device configuration supplied to the backend construction context.</i></param>
        /// <param name="logger">🖨️ <i>Shared logger supplied to the backend construction context and resolver.</i></param>
        /// <returns>🛠️ <i>A new <see cref="IInputBackendResolver"/> configured with the created backend context.</i></returns>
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
