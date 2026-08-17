using System;

using TKingEngine.Abstractions.Infrastructure.Windowing.Backend;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.Infrastructure.Window.API.SilkNet;
using TKingEngine.Infrastructure.Window.API.SilkNet.Settings;
using TKingEngine.Infrastructure.Window.Backend.Context;

using TKingEngine.Internal.Window.Config;
using TKingEngine.Internal.Window.Settings;

namespace TKingEngine.Infrastructure.Window.Backend.Resolver
{
    /// <summary>
    ///     🛠️ Concrete resolver responsible for mapping backend settings to platform-specific window backend implementations.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <see cref="WindowBackendResolver"/> serves as an intentional composition boundary between root engine
    ///         configuration and concrete windowing API implementations.
    ///     </para>

    ///     <para>
    ///         It evaluates incoming <see cref="WindowSettings"/>, selects the matching backend implementation
    ///         and constructs it using the deferred <see cref="WindowBackendContext"/>.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="IWindowBackendResolver"/>
    ///         <seealso cref="WindowBackendContext"/>
    ///         <seealso cref="SilkNetWindowBackend"/>
    ///     </para>
    /// </remarks>
    internal sealed class WindowBackendResolver : IWindowBackendResolver
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console Logger instance.</i></summary>
        private readonly        ILogger     logger;
        /// <summary>📦 <i>Logging Category.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Backend;
        /// <summary>🧭 <i>Logging Context identifier.</i></summary>
        private static readonly string      LogContext  = "WindowBackendResolver";

        /// <summary>📋 <i>Deferred context holding backend construction parameters.</i></summary>
        private readonly WindowBackendContext context;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="WindowBackendResolver"/> class with execution context and logger.
        /// </summary>
        /// <param name="context">📋 <i>Deferred context containing backend initialization parameters.</i></param>
        /// <param name="logger">🖨️ <i>Shared engine logger for diagnostic output.</i></param>
        public WindowBackendResolver(
            WindowBackendContext context,
            ILogger              logger
            )
        {
            this.context = context;
            this.logger  = logger;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // BACKEND RESOLVER
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public IWindowBackend Resolve(
            WindowSettings settings,
            WindowConfig   config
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

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPER
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>💥 Logs the failure and throws a <see cref="NotSupportedException"/> for unsupported backend settings.</summary>
        private IWindowBackend ThrowUnsupportedSettings(string settingsName)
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
