using System;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Infrastructure.Windowing.API.SilkNet.Settings;
using TKingEngine.Abstractions.Infrastructure.Windowing.Backend;
using TKingEngine.Abstractions.Infrastructure.Windowing.Backend.Config;
using TKingEngine.Abstractions.Infrastructure.Windowing.Backend.Settings;
using TKingEngine.Infrastructure.Windowing.API.SilkNet;

namespace TKingEngine.Infrastructure.Windowing.Backend
{
    /// <summary>
    ///     ⚙️ Resolves a concrete window backend from abstract window settings.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <see cref="WindowBackendResolver"/> is the single intentional seam
    ///         between <c>TKingEngine.Root</c> and <c>TKingEngine.Infrastructure</c>.
    ///     </para>
    ///
    ///     <para>
    ///         It maps <see cref="WindowBackendSettings"/> directly to a concrete
    ///         <see cref="IWindowBackend"/> — no factory layer in between.
    ///     </para>
    ///
    ///     <para>
    ///         All construction-time dependencies (graphics settings, logger) are
    ///         provided via <see cref="WindowBackendContext"/> and resolved during
    ///         the Activate phase.
    ///     </para>
    ///
    ///     <para>
    ///         Layer: <c>TKingEngine.Infrastructure</c> (composition seam boundary).
    ///     </para>
    /// </remarks>
    public sealed class WindowBackendResolver :
        IWindowBackendResolver
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ 🧠 Console Logger
        private readonly        ILogger     logger;
        // ═══ 📦 Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Backend;
        // ═══ 🧭 Logging Context
        private static readonly string      LogContext  = "WindowBackendResolver";

        // ═══ ⚙️ Deferred backend construction context
        private readonly WindowBackendContext context;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚀 Initializes a new instance of <see cref="WindowBackendResolver"/>.
        /// </summary>
        /// <param name="context">
        ///     Deferred backend construction context (graphics settings, logger).
        /// </param>
        /// <param name="logger">Shared engine logger.</param>
        public WindowBackendResolver(
            WindowBackendContext context,
            ILogger              logger
            )
        {
            this.context = context;
            this.logger  = logger;
        }

        // ════════════════════════════════════════════════════════════
        // BACKEND RESOLVER
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public IWindowBackend Resolve(
            WindowBackendSettings settings,
            WindowConfig          config
            )
        {
            logger.Debug(
                LogCategory,
                LogContext,
                $"Resolving window backend for settings type: '{settings.GetType().Name}'"
            );

            IWindowBackend backend = settings switch
            {
                SilkNetWindowSettings =>
                    new SilkNetWindowBackend(
                        config,
                        context.RendererConfig,
                        context.GraphicsSettings,
                        context.Logger
                    ),

                // GlfwWindowSettings =>
                //     new GlfwWindowBackend(...),

                _ => ThrowUnsupportedSettings(settings.GetType().Name)
            };

            logger.Info(
                LogCategory,
                LogContext,
                $"Window backend resolved: '{backend.GetType().Name}'"
            );

            return backend;
        }

        // ════════════════════════════════════════════════════════════
        // HELPER
        // ════════════════════════════════════════════════════════════
        /// <summary>❌ Throws an exception for unsupported backend settings types.</summary>
        private IWindowBackend ThrowUnsupportedSettings(
            string settingsName
            )
        {
            string message =
                $"No backend registered for settings type '{settingsName}'. " +
                $"Add the corresponding case to WindowBackendResolver.";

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
