using System;

using TKingEngine.Abstractions.Engine.Infrastructure.Graphics.API.Vulkan.Settings;
using TKingEngine.Abstractions.Engine.Infrastructure.Graphics.Backend;
using TKingEngine.Abstractions.Engine.Infrastructure.Graphics.Backend.Settings;
using TKingEngine.Abstractions.Engine.Infrastructure.Logger;

using TKingEngine.Infrastructure.Graphics.API.Vulkan;

namespace TKingEngine.Infrastructure.Graphics
{
    /// <summary>
    ///     Maps <see cref="GraphicsBackendSettings"/> to the correct
    ///     <see cref="IRendererBackendFactory"/> and produces a fully
    ///     wired <see cref="IRendererBackend"/>.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <see cref="RendererBackendResolver"/> is the <b>single intentional seam</b>
    ///         between <c>TKingEngine.Modules.Graphic</c> and
    ///         <c>TKingEngine.Infrastructure</c>. It is the ONLY class in the
    ///         Modules layer permitted to reference Infrastructure types.
    ///     </para>
    ///     <para>
    ///         All context required for backend construction (window handle, event bus,
    ///         logger, config) is captured at construction time via
    ///         <see cref="RendererContext"/>. <see cref="Resolve"/> therefore exposes
    ///         a minimal one-parameter API to callers.
    ///     </para>
    ///
    ///     Layer: TKingEngine.Modules.Graphic (composition seam → Infrastructure)
    /// </remarks>
    public sealed class RendererBackendResolver : IRendererBackendResolver
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Console Logger
        private readonly        ILogger     logger;
        // ═══ Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Render;
        // ═══ Logging Context
        private static readonly string      LogContext  = "BackendResolver";

        // ═══ All construction-time context — evaluated lazily on Resolve()
        private readonly RendererContext context;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initializes the resolver with all pre-captured backend context.
        ///     No GPU resources are allocated here.
        /// </summary>
        /// <param name="context">
        ///     Carries the deferred window handle, event bus, logger, and
        ///     renderer config needed to construct any backend.
        /// </param>
        public RendererBackendResolver(
            RendererContext  context,
            ILogger          logger
            )
        {
            this.context         = context;
            this.logger          = logger;
        }

        // ════════════════════════════════════════════════════════════
        // IRendererBackendResolver
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public IRendererBackend Resolve(GraphicsBackendSettings settings)
        {
            context.Logger.Debug(
                LogCategory,
                LogContext,
                $"Resolving backend factory for settings type: '{settings.GetType().Name}'"
            );

            // ═══ Evaluate deferred providers — safe because Resolve() is called
            // ═══ during the Activate phase, after the window is fully loaded.
            var windowHandle = context.WindowHandleProvider();
            var eventBus     = context.EventBusProvider();

            IRendererBackendFactory factory = settings switch
            {
                VulkanSettings =>
                    new VulkanRendererBackendFactory(
                        context.ModuleContext,
                        context.ModuleRegistry,
                        context.RuntimeRegistry,
                        eventBus,
                        logger
                    ),

                // OpenGLSettings =>
                //     new OpenGLRendererBackendFactory(),

                _ => throw new NotSupportedException(
                    $"No backend factory registered for settings type " +
                    $"'{settings.GetType().Name}'. " +
                    $"Add the corresponding case to RendererBackendResolver."
                )
            };

            context.Logger.Info(
                LogCategory,
                LogContext,
                $"Backend factory resolved: '{factory.GetType().Name}'"
            );

            return factory.Create(context.Config, windowHandle);
        }
    }
}
