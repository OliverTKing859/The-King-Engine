using System;

using TKingEngine.Abstractions.Infrastructure.Graphics.API.Vulkan.Settings;
using TKingEngine.Abstractions.Infrastructure.Graphics.Backend;
using TKingEngine.Abstractions.Infrastructure.Graphics.Backend.Settings;
using TKingEngine.Abstractions.Infrastructure.Logger;

using TKingEngine.Infrastructure.Graphics.API.Vulkan;

namespace TKingEngine.Infrastructure.Graphics
{
    /// <summary>
    ///     ⚙️ Resolves a concrete rendering backend from abstract graphics settings.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <see cref="RendererBackendResolver"/> is the single intentional seam
    ///         between <c>TKingEngine.Modules.Graphic</c> and
    ///         <c>TKingEngine.Infrastructure</c>.
    ///     </para>
    ///
    ///     <para>
    ///         It maps <see cref="GraphicsBackendSettings"/> to a concrete
    ///         <see cref="IRendererBackendFactory"/> implementation and produces a fully
    ///         wired <see cref="IRendererBackend"/>.
    ///     </para>
    ///
    ///     <para>
    ///         All construction-time dependencies (window handle, event bus, logger)
    ///         are provided via <see cref="RendererBackendContext"/> and resolved lazily
    ///         during the Activate phase.
    ///     </para>
    ///
    ///     <para>
    ///         Layer: <c>TKingEngine.Infrastructure</c> (composition seam boundary).
    ///     </para>
    /// </remarks>
    public sealed class RendererBackendResolver :
        IRendererBackendResolver
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ 🧠 Console Logger
        private readonly        ILogger     logger;
        // ═══ 📦 Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Render;
        // ═══ 🧭 Logging Context
        private static readonly string      LogContext  = "RendererBackendResolver";

        // ═══ ⚙️ Deferred backend construction context
        private readonly RendererBackendContext context;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚀 Initializes a new instance of <see cref="RendererBackendResolver"/>.
        /// </summary>
        /// <param name="context">
        ///     Deferred backend construction context (window, event bus, logger).
        /// </param>
        /// <param name="logger">Shared engine logger.</param>
        public RendererBackendResolver(
            RendererBackendContext context,
            ILogger                logger
            )
        {
            this.context         = context;
            this.logger          = logger;
        }

        // ════════════════════════════════════════════════════════════
        // IRendererBackendResolver
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public IRendererBackend Resolve(
            GraphicsBackendSettings settings
            )
        {
            logger.Debug(
                LogCategory,
                LogContext,
                $"Resolving backend factory for settings type: '{settings.GetType().Name}'"
            );

            // ═══ ⚙️ Resolve deferred runtime dependencies (safe during Activate phase)
            var windowHandle = context.WindowHandleProvider();
            var eventBus     = context.EventBusProvider();

            IRendererBackendFactory factory = settings switch
            {
                VulkanSettings =>
                    new VulkanBackendFactory(
                        eventBus,
                        logger
                    ),

                // OpenGLSettings =>
                //     new OpenGLRendererBackendFactory(),

                _ => ThrowUnsupportedSettings(settings.GetType().Name)
            };

            logger.Info(
                LogCategory,
                LogContext,
                $"Backend factory resolved: '{factory.GetType().Name}'"
            );

            return factory.Create(settings, windowHandle);
        }

        // ════════════════════════════════════════════════════════════
        // HELPER
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     ❌ Throws an exception for unsupported backend settings types.
        /// </summary>
        private IRendererBackendFactory ThrowUnsupportedSettings(
            string settingsName
            )
        {
            string message =
                $"No backend factory registered for settings type '{settingsName}'. " +
                $"Add the corresponding case to RendererBackendResolver.";

            logger.Error(
                LogCategory,
                LogContext,
                message
            );

            throw new NotSupportedException($"{LogCategory}:{LogContext} {message}");
        }
    }
}
