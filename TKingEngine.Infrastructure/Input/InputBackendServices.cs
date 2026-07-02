using System;

using TKingEngine.Abstractions.Infrastructure.Input.API.SilkNet.Config;
using TKingEngine.Abstractions.Infrastructure.Input.Backend;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Window.Input;

namespace TKingEngine.Infrastructure.Input
{
    /// <summary>
    ///     ⚙️ Entry point for input backend construction.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Builds an <see cref="InputBackendContext"/> from deferred
    ///         runtime dependencies and returns a ready-to-use
    ///         <see cref="IInputBackendResolver"/>.
    ///     </para>
    ///
    ///     <para>
    ///         Layer: <c>TKingEngine.Infrastructure</c> (composition seam boundary).
    ///     </para>
    /// </remarks>
    public sealed class InputBackendServices
        : IInputBackendServices
    {
        // ════════════════════════════════════════════════════════════
        // CREATE RESOVLER
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public IInputBackendResolver CreateResolver(
            Func<IWindowInputContext> windowInputContextProvider,
            InputDeviceConfig deviceConfig,
            ILogger logger
            )
        {
            // ═══ Build input execution context
            var inputContext = new InputBackendContext(
                windowInputContextProvider,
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
