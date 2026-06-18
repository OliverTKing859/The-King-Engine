using System;

using TKingEngine.Abstractions.Engine.Infrastructure.Graphics.Backend;
using TKingEngine.Abstractions.Engine.Infrastructure.Logger;
using TKingEngine.Abstractions.Engine.Infrastructure.Window.Handle;
using TKingEngine.Abstractions.Engine.Infrastructure.Graphics.Backend.Config;
using TKingEngine.Abstractions.Engine.Core.Event;
using TKingEngine.Abstractions.Engine.Core.Modules.Context;
using TKingEngine.Abstractions.Engine.Core.Modules.Registry;
using TKingEngine.Abstractions.Engine.Core.Runtime.Registry;

namespace TKingEngine.Infrastructure.Graphics.API.Vulkan
{
    /// <summary>
    ///     Factory responsible for creating the Vulkan rendering backend.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         This factory has been refactored to follow the orchestrator pattern.
    ///         It no longer constructs individual Vulkan resources.
    ///     </para>
    ///
    ///     <para>
    ///         Responsibilities:
    ///     </para>
    ///     <list type="number">
    ///         <item>
    ///             <description>Create module infrastructure (context, registry)</description>
    ///         </item>
    ///         <item>
    ///             <description>Create VulkanOrchestrator</description>
    ///         </item>
    ///         <item>
    ///             <description>Create VulkanRendererBackend</description>
    ///         </item>
    ///     </list>
    ///
    ///     <para>
    ///         All Vulkan resource construction is now delegated to the orchestrator
    ///         and its registered modules.
    ///     </para>
    ///
    ///     <para>
    ///         ⚠ ARCHITECTURAL BOUNDARY:
    ///         This factory must NOT create Vulkan modules directly.
    ///         Module registration is the exclusive responsibility of VulkanOrchestrator.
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

        // ═══ Engine services required by Vulkan modules
        private readonly Func<IEventBus> eventBusProvider;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initializes the factory with engine-wide services that the Vulkan stack requires.
        /// </summary>
        /// <param name="eventBusProvider">
        ///     Provides the engine event bus (required by VulkanSwapchainModule
        ///     for resize event handling). Passed as a delegate to avoid construction-time dependency cycles.
        /// </param>
        /// <param name="logger">
        ///     Engine-wide logger.
        /// </param>
        public VulkanRendererBackendFactory(
            Func<IEventBus> eventBusProvider,
            ILogger         logger
            )
        {
            this.eventBusProvider = eventBusProvider;
            this.logger           = logger;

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
        ///     Creates a fully initialized Vulkan rendering backend.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         This method has been refactored to follow the orchestrator pattern.
        ///         It no longer constructs individual Vulkan resources.
        ///     </para>
        ///
        ///     <para>
        ///         Construction flow:
        ///     </para>
        ///     <list type="number">
        ///         <item>
        ///             <description>Create module infrastructure (IModuleContext, IModuleRegistry, IRuntimeRegistry)</description>
        ///         </item>
        ///         <item>
        ///             <description>Create VulkanOrchestrator (injects module infrastructure)</description>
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
        ///
        ///     <para>
        ///         Configuration and native window handle are currently not used
        ///         but are required by the IRendererBackendFactory interface.
        ///         They will be passed to Vulkan modules during the wire phase.
        ///     </para>
        /// </remarks>
        /// <param name="config">
        ///     Renderer configuration (e.g., resolution, VSync settings).
        ///     Will be passed to VulkanSwapchainModule during wire phase.
        /// </param>
        /// <param name="nativeWindowHandle">
        ///     Platform-specific window handle for surface creation.
        ///     Will be passed to VulkanDeviceModule during wire phase.
        /// </param>
        /// <returns>
        ///     A VulkanRendererBackend instance ready for initialization.
        /// </returns>
        public IRendererBackend Create(
            RendererConfig config,
            INativeWindowHandle nativeWindowHandle
            )
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Building Vulkan renderer backend…"
            );

            // ═══ 1. Create module infrastructure
            IModuleContext   moduleContext   = new ModuleContext();
            IModuleRegistry  moduleRegistry  = new ModuleRegistry(moduleContext);
            IRuntimeRegistry runtimeRegistry = new RuntimeRegistry();

            // ═══ 2. Store configuration for modules
            // TODO: Pass config and nativeWindowHandle to modules via a dedicated VulkanBuildContext
            // For now, modules will need to receive these during Wire phase

            // ═══ 3. Create orchestrator
            var vkOrchestrator = new VulkanOrchestrator(
                logger,
                moduleContext,
                moduleRegistry,
                runtimeRegistry
            );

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
