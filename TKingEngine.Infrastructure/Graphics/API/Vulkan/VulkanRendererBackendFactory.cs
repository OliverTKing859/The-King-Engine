using TKingEngine.Abstractions.Engine.Core.Event;
using TKingEngine.Abstractions.Engine.Core.Modules.Context;
using TKingEngine.Abstractions.Engine.Core.Modules.Registry;
using TKingEngine.Abstractions.Engine.Core.Runtime.Registry;
using TKingEngine.Abstractions.Engine.Infrastructure.Graphics.Backend;
using TKingEngine.Abstractions.Engine.Infrastructure.Graphics.Backend.Config;
using TKingEngine.Abstractions.Engine.Infrastructure.Logger;
using TKingEngine.Abstractions.Engine.Infrastructure.Window.Handle;
namespace TKingEngine.Infrastructure.Graphics.API.Vulkan
{
    /// <summary>
    ///     Factory responsible for creating the Vulkan rendering backend.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         This factory has been refactored to follow the orchestrator pattern.
    ///         It no longer constructs individual Vulkan resources or module infrastructure.
    ///     </para>
    ///
    ///     <para>
    ///         All dependencies (module infrastructure, engine services) are injected
    ///         by the Core layer via constructor injection.
    ///     </para>
    ///
    ///     <para>
    ///         Responsibilities:
    ///     </para>
    ///     <list type="number">
    ///         <item>
    ///             <description>Create VulkanOrchestrator (with injected infrastructure)</description>
    ///         </item>
    ///         <item>
    ///             <description>Create VulkanRendererBackend</description>
    ///         </item>
    ///     </list>
    ///
    ///     <para>
    ///         ⚠ ARCHITECTURAL BOUNDARY:
    ///         This factory (Infrastructure layer) does NOT create Core implementations.
    ///         All Core infrastructure is provided via dependency injection.
    ///     </para>
    /// </remarks>
    public class VulkanRendererBackendFactory : IRendererBackendFactory
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Console Logger
        private readonly        ILogger     logger;
        // ═══ Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Vulkan;
        // ═══ Logging Context
        private static readonly string      LogContext  = "BackendFactory";

        // ═══ Engine-global module system — forwarded to VulkanOrchestrator
        private readonly IModuleContext   moduleContext;
        private readonly IModuleRegistry  moduleRegistry;
        private readonly IRuntimeRegistry runtimeRegistry;

        // ═══ Engine services (injected by Core layer)
        private readonly IEventBus eventBus;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initializes the factory with all required dependencies.
        /// </summary>
        /// <param name="moduleContext">
        ///     Engine-global module context. Provided by the Engine Composition Root.
        /// </param>
        /// <param name="moduleRegistry">
        ///     Engine-global module registry. Provided by the Engine Composition Root.
        /// </param>
        /// <param name="runtimeRegistry">
        ///     Engine-global runtime registry. Provided by the Engine Composition Root.
        /// </param>
        /// <param name="eventBus">
        ///     Engine event bus (required by VulkanSwapchainModule for resize events).
        /// </param>
        /// <param name="logger">Engine-wide logger.</param>
        public VulkanRendererBackendFactory(
            IModuleContext   moduleContext,
            IModuleRegistry  moduleRegistry,
            IRuntimeRegistry runtimeRegistry,
            IEventBus        eventBus,
            ILogger          logger
            )
        {
            this.moduleContext   = moduleContext;
            this.moduleRegistry  = moduleRegistry;
            this.runtimeRegistry = runtimeRegistry;
            this.eventBus        = eventBus;
            this.logger          = logger;

            logger.Debug(
                LogCategory,
                LogContext,
                "VulkanRendererBackendFactory constructed"
            );
        }

        // ════════════════════════════════════════════════════════════
        // IRendererBackendFactory
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Creates a Vulkan rendering backend.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         Construction flow:
        ///     </para>
        ///     <list type="number">
        ///         <item>
        ///             <description>
        ///                 Create VulkanOrchestrator — injects engine-global module system
        ///                 + per-backend engine services.
        ///             </description>
        ///         </item>
        ///         <item>
        ///             <description>Create VulkanRendererBackend (injects orchestrator)</description>
        ///         </item>
        ///         <item>
        ///             <description>Return backend (initialization deferred to backend.Initialize())</description>
        ///         </item>
        ///     </list>
        ///
        ///     <para>
        ///         ⚠ IMPORTANT:
        ///         The returned backend is NOT yet initialized.
        ///         The caller must invoke <c>backend.Initialize()</c> to trigger
        ///         the orchestrator build pipeline.
        ///     </para>
        /// </remarks>
        /// <param name="config">
        ///     Renderer configuration (e.g., resolution, VSync settings).
        /// </param>
        /// <param name="nativeWindowHandle">
        ///     Platform-specific window handle for surface creation.
        /// </param>
        /// <returns>
        ///     A VulkanRendererBackend instance ready for initialization.
        /// </returns>
        public IRendererBackend Create(
            RendererConfig      config,
            INativeWindowHandle nativeWindowHandle
            )
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Building Vulkan renderer backend…"
            );

            // ═══ 1. Create orchestrator with all dependencies
            var vkOrchestrator = new VulkanOrchestrator(
                logger,
                moduleContext,
                moduleRegistry,
                runtimeRegistry,
                eventBus,
                config,
                nativeWindowHandle
            );

            // ═══ 2. Create backend (owns orchestrator)
            var backend = new VulkanRendererBackend(
                vkOrchestrator,
                logger
            );

            logger.Info(
                LogCategory,
                LogContext,
                "Vulkan renderer backend created (not yet initialized)."
            );

            return backend;
        }
    }
}
