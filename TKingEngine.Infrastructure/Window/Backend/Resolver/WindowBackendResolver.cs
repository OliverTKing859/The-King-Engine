using System;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Window;

using TKingEngine.Infrastructure.Window.API.SilkNet;
using TKingEngine.Infrastructure.Window.API.SilkNet.Settings;
using TKingEngine.Infrastructure.Window.Backend.Context;

using TKingEngine.Internal.Window.Config;
using TKingEngine.Internal.Window.Settings;

namespace TKingEngine.Infrastructure.Window.Backend.Resolver
{
    /// <summary>
    ///     🛠️ Resolves window backend implementations from their corresponding window settings.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         🧭 <see cref="WindowBackendResolver"/> forms the composition boundary between
    ///         window configuration and concrete window backend implementations.
    ///     </para>
    ///
    ///     <para>
    ///         🔀 The resolver evaluates the runtime type of the provided <see cref="WindowSettings"/>
    ///         and constructs the corresponding <see cref="IWindowBackend"/> using the
    ///         deferred <see cref="WindowBackendContext"/>.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="IWindowBackendResolver"/>
    ///         <seealso cref="WindowBackendContext"/>
    ///         <seealso cref="SilkNetWindowSettings"/>
    ///         <seealso cref="SilkNetWindowBackend"/>
    ///     </para>
    /// </remarks>
    internal sealed class WindowBackendResolver : IWindowBackendResolver
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Logger used for backend resolution diagnostics.</i></summary>
        private readonly        ILogger     logger;
        /// <summary>📦 <i>Logging Category.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Backend;
        /// <summary>🧭 <i>Logging context identifier for the window backend resolver.</i></summary>
        private static readonly string      LogContext  = nameof(WindowBackendResolver);

        /// <summary>📋 <i>Deferred context containing the dependencies required for backend construction.</i></summary>
        private readonly WindowBackendContext context;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="WindowBackendResolver"/> class.
        /// </summary>
        /// <param name="context">📋 Deferred context containing the dependencies required for backend construction.</param>
        /// <param name="logger">🖨️ Shared engine logger used for diagnostic output.</param>
        public WindowBackendResolver(
            WindowBackendContext context,
            ILogger              logger
            )
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(logger);

            this.context = context;
            this.logger  = logger;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // BACKEND RESOLVER
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public IWindowBackend Resolve(
            WindowId       id,
            WindowSettings settings,
            WindowConfig   config
            )
        {
            ArgumentNullException.ThrowIfNull(settings);
            ArgumentNullException.ThrowIfNull(config);

            logger.Debug(
                LogCategory,
                LogContext,
                $"Resolving window backend for settings type: '{settings.GetType().Name}'"
            );

            IWindowBackend backend = settings switch
            {
                SilkNetWindowSettings =>
                    new SilkNetWindowBackend(
                        id,
                        config,
                        context.RendererConfig,
                        context.GraphicsSettings,
                        logger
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
        /// <summary>
        ///     💥 Logs an unsupported backend setting and throws a <see cref="NotSupportedException"/>.
        /// </summary>
        /// <param name="settingsName">
        ///     📦 Runtime type name of the unsupported window settings.
        /// </param>
        /// <returns>
        ///     ⚙️ This method never returns normally.
        /// </returns>
        /// <exception cref="NotSupportedException">
        ///     Thrown when no window backend is registered for the specified settings type.
        /// </exception>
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
