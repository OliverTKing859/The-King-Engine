using System;

using TKingEngine.Abstractions.Infrastructure.Graphics.API.Vulkan.Settings;
using TKingEngine.Abstractions.Infrastructure.Graphics.Backend;
using TKingEngine.Abstractions.Infrastructure.Graphics.Backend.Settings;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Infrastructure.Graphics.API.Vulkan;

namespace TKingEngine.Infrastructure.Graphics.Backend
{
    /// <summary>
    ///     🧱 Resolves renderer backend implementations from graphics backend settings.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The resolver performs backend selection and creates the corresponding backend instance.
    ///     </para>
    ///     <para>
    ///         ⚙️ <i>Execution flow:</i>
    ///         Evaluates incoming settings types and uses the shared <see cref="GraphicsBackendContext"/>
    ///         to supply required runtime handles during construction.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="IGraphicsBackendResolver"/>
    ///         <seealso cref="GraphicsBackendContext"/>
    ///         <seealso cref="VulkanBackend"/>
    ///     </para>
    /// </remarks>
    public sealed class GraphicsBackendResolver : IGraphicsBackendResolver
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console logger instance for resolution tracing.</i></summary>
        private readonly        ILogger     logger;
        /// <summary>📦 <i>Logging category classification for backend operations.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Backend;
        /// <summary>🧭 <i>Logging context identifier for the resolver component.</i></summary>
        private static readonly string      LogContext  = "RendererBackendResolver";

        /// <summary>📦 <i>Deferred backend dependencies and handles context.</i></summary>
        private readonly GraphicsBackendContext context;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="GraphicsBackendResolver"/> class.
        /// </summary>
        /// <param name="context">📦 <i>Deferred context containing initialization handles.</i></param>
        /// <param name="logger">🖨️ <i>Shared logging service for operational output.</i></param>
        public GraphicsBackendResolver(
            GraphicsBackendContext context,
            ILogger                logger
            )
        {
            this.context         = context;
            this.logger          = logger;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // BACKEND RESOLVER
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public IRendererBackend Resolve(GraphicsBackendSettings settings)
        {
            logger.Debug(
                LogCategory,
                LogContext,
                $"Resolving backend factory for settings type: '{settings.GetType().Name}'"
            );

            // ═══ ⚙️ Resolve deferred runtime dependencies (safe during Activate phase)

            IRendererBackend backend = settings switch
            {
                VulkanSettings =>
                    new VulkanBackend(
                        context.WindowHandle,
                        context.EventBus,
                        context.Logger
                    ),

                // OpenGLSettings =>
                //     new OpenGLRendererBackendFactory(),

                _ => ThrowUnsupportedSettings(settings.GetType().Name)
            };

            logger.Info(
                LogCategory,
                LogContext,
                $"Backend resolved: '{backend.GetType().Name}'"
            );

            return backend;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPER
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     💥 Throws an exception when encountering an unsupported settings type.
        /// </summary>
        /// <param name="settingsName">📄 <i>The type name of the unhandled settings instance.</i></param>
        /// <returns>🛠️ <i>Never returns; strictly throws <see cref="NotSupportedException"/>.</i></returns>
        /// <exception cref="NotSupportedException">💥 <i>Always thrown to indicate a missing backend mapping</i></exception>
        private IRendererBackend ThrowUnsupportedSettings(string settingsName)
        {
            string message =
                $"No backend registered for settings type '{settingsName}'. " +
                $"Add the corresponding case to RendererBackendResolver.";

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
