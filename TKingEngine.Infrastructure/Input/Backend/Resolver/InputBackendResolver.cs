using System;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Infrastructure.Input.API.SilkNet;
using TKingEngine.Infrastructure.Input.API.SilkNet.Settings;
using TKingEngine.Infrastructure.Input.Backend.Context;

using TKingEngine.Internal.Input.Backend;
using TKingEngine.Internal.Input.Backend.Settings;

namespace TKingEngine.Infrastructure.Input.Backend.Resolver
{
    /// <summary>
    ///     🛠️ Concrete backend resolver implementation mapping backend settings directly to concrete hardware API implementations.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Acts as an intentional composition boundary in the infrastructure layer.
    ///         It evaluates the runtime type of the provided <see cref="InputBackendSettings"/> instance and resolves the matching backend implementation.
    ///     </para>
    ///
    ///     <para>
    ///         The selection process uses direct pattern matching across supported configuration types:
    ///         <list type="bullet">
    ///             <item>
    ///                 <term><see cref="SilkNetInputSettings"/></term>
    ///                 <description>🖥️ <i>Instantiates a <see cref="SilkNetInputBackend"/> driver.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="IInputBackendResolver"/>
    ///         <seealso cref="InputBackendContext"/>
    ///         <seealso cref="IInputBackend"/>
    ///     </para>
    /// </remarks>
    internal sealed class InputBackendResolver : IInputBackendResolver
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Central diagnostic logger instance.</i></summary>
        private readonly        ILogger     logger;
        /// <summary>📦 <i>Logging category assigned to input backend resolution diagnostics.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Backend;
        /// <summary>🧭 <i>Logging context identifier for internal diagnostic routing.</i></summary>
        private static readonly string      LogContext  = "InputBackendResolver";

        /// <summary>📒 <i>Encapsulated deferred input backend construction context.</i></summary>
        private readonly InputBackendContext context;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="InputBackendResolver"/> class with specified initialization context and logger.
        /// </summary>
        /// <param name="context">📒 <i>Deferred construction context containing native handles and configuration parameters.</i></param>
        /// <param name="logger">🖨️ <i>Logging service instance used for diagnostic outputs.</i></param>
        public InputBackendResolver(
            InputBackendContext context,
            ILogger             logger
            )
        {
            this.context = context;
            this.logger  = logger;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // BACKEND RESOLVER
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Resolves and instantiates the matching concrete input backend driver based on input backend settings type.
        /// </remarks>
        /// <param name="settings">📦 <i>Abstract settings defining target input backend driver configurations.</i></param>
        /// <returns>Fully initialized concrete <see cref="IInputBackend"/> driver instance.</returns>
        /// <exception cref="NotSupportedException">💥 <i>Thrown when provided settings type lacks a registered backend implementation.</i></exception>
        public IInputBackend Resolve(InputSettings settings)
        {
            logger.Debug(
                LogCategory,
                LogContext,
                $"Resolving input backend for settings type: '{settings.GetType().Name}'"
            );

            IInputBackend backend = settings switch
            {
                SilkNetInputSettings =>
                    new SilkNetInputBackend(
                        context,
                        logger
                    ),

                // SDLInputSettings =>
                //     new SDLInputBackend(context),

                _ => ThrowUnsupportedSettings(settings.GetType().Name)
            };

            logger.Info(
                LogCategory,
                LogContext,
                $"Input backend resolved: '{backend.GetType().Name}'"
            );

            return backend;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPER
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>💥 Creates and throws a NotSupportedException for unsupported backend settings while emitting a diagnostic log entry.</summary>
        private IInputBackend ThrowUnsupportedSettings(string settingsName)
        {
            string message =
                $"No input backend registered for settings type '{settingsName}'. " +
                $"Add the corresponding case to InputBackendResolver.";

            logger.Error(
                LogCategory,
                LogContext,
                message
            );

            throw new NotSupportedException(
                $"{LogCategory}:{LogContext} {message}"
            );
        }
    }
}
