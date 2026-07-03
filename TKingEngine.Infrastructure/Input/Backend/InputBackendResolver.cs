using System;
using TKingEngine.Abstractions.Infrastructure.Input.API.SilkNet.Settings;
using TKingEngine.Abstractions.Infrastructure.Input.Backend;
using TKingEngine.Abstractions.Infrastructure.Input.Backend.Settings;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Infrastructure.Input.API.SilkNet;


namespace TKingEngine.Infrastructure.Input.Backend
{
    /// <summary>
    ///     ⚙️ Resolves a concrete input backend from abstract settings.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <see cref="InputBackendResolver"/> is the single intentional seam
    ///         between <c>TKingEngine.Root</c> and <c>TKingEngine.Infrastructure</c>.
    ///     </para>
    ///
    ///     <para>
    ///         It maps <see cref="InputBackendSettings"/> directly to a concrete
    ///         <see cref="IInputBackend"/> — no factory layer in between.
    ///     </para>
    ///
    ///     <para>
    ///         Layer: <c>TKingEngine.Infrastructure</c> (composition seam boundary).
    ///     </para>
    /// </remarks>
    public sealed class InputBackendResolver
        : IInputBackendResolver
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ 🧠 Console Logger
        private readonly        ILogger     logger;
        // ═══ 📦 Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Backend;
        // ═══ 🧭 Logging Context
        private static readonly string      LogContext  = "InputBackendResolver";

        // ═══ ⚙️ Deferred backend construction context
        private readonly InputBackendContext context;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚀 Initializes a new instance of <see cref="InputBackendResolver"/>.
        /// </summary>
        /// <param name="context">
        ///     Deferred backend construction context (window, device config, logger).
        /// </param>
        /// <param name="logger">Shared engine logger.</param>
        public InputBackendResolver(
            InputBackendContext context,
            ILogger             logger
            )
        {
            this.context = context;
            this.logger  = logger;
        }

        // ════════════════════════════════════════════════════════════
        // BACKEND RESOLVER
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public IInputBackend Resolve(
            InputBackendSettings settings
            )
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

                _ => ThrowUnsupportedSettings(
                    settings.GetType().Name
                )
            };

            logger.Info(
                LogCategory,
                LogContext,
                $"Input backend resolved: '{backend.GetType().Name}'"
            );

            return backend;
        }

        // ════════════════════════════════════════════════════════════
        // HELPER
        // ════════════════════════════════════════════════════════════
        /// <summary>❌ Throws for unsupported backend settings types.</summary>
        private IInputBackend ThrowUnsupportedSettings(
            string settingsName
            )
        {
            string message =
                $"No input backend registered for settings type '{settingsName.GetType().Name}'. " +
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
