using System;
using System.Collections.Generic;

using TKingEngine.Abstractions.Engine.Core.Event;
using TKingEngine.Abstractions.Engine.Core.Modules;
using TKingEngine.Abstractions.Engine.Core.Modules.Context;
using TKingEngine.Abstractions.Engine.Core.Modules.Registry;
using TKingEngine.Abstractions.Engine.Core.Runtime.Cycle;
using TKingEngine.Abstractions.Engine.Core.Runtime.Registry;
using TKingEngine.Abstractions.Engine.Infrastructure.Graphics.Backend.Config;
using TKingEngine.Abstractions.Engine.Infrastructure.Logger;
using TKingEngine.Abstractions.Engine.Infrastructure.Window.Handle;

using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkCommandModule;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkCoreModule;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkDeviceModule;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkPipelineModule;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkRenderModule;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkResourceModule;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkSwapchainModule;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkSynchronisationModule;

namespace TKingEngine.Infrastructure.Graphics.API.Vulkan
{
    /// <summary>
    ///     Central composition root responsible for constructing, wiring,
    ///     validating, activating, and disposing all Vulkan backend modules.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <see cref="VulkanOrchestrator"/> is the Vulkan equivalent of
    ///         <c>EngineOrchestrator</c>.  It is the single place in the codebase
    ///         with authoritative knowledge of Vulkan module registration order,
    ///         startup dependency graph, and shutdown sequence.
    ///     </para>
    ///
    ///     <para>
    ///         The orchestrator executes the Vulkan backend startup lifecycle
    ///         in the following deterministic phases:
    ///     </para>
    ///
    ///     <list type="number">
    ///         <item>
    ///             <description>Register engine services into module context.</description>
    ///         </item>
    ///         <item>
    ///             <description>Register Vulkan modules into the context.</description>
    ///         </item>
    ///         <item>
    ///             <description>Build — each module constructs its owned Vulkan resources.</description>
    ///         </item>
    ///         <item>
    ///             <description>Wire — modules resolve cross-module dependencies.</description>
    ///         </item>
    ///         <item>
    ///             <description>Validate — modules assert their runtime integrity.</description>
    ///         </item>
    ///         <item>
    ///             <description>Activate — modules enter their runtime-ready state.</description>
    ///         </item>
    ///         <item>
    ///             <description>Runtime — modules register runtime callbacks.</description>
    ///         </item>
    ///     </list>
    ///
    ///     <para>
    ///         Shutdown executes a single additional phase:
    ///     </para>
    ///
    ///     <list type="number">
    ///         <item>
    ///             <description>
    ///                 Dispose — modules release all owned Vulkan resources
    ///                 in REVERSE registration order.
    ///             </description>
    ///         </item>
    ///     </list>
    ///
    ///     <para>
    ///         <see cref="VulkanOrchestrator"/> does NOT own any Vulkan resources.
    ///         Resource ownership belongs exclusively to the individual modules.
    ///     </para>
    ///
    ///     <para>
    ///         Layer: <c>TKingEngine.Infrastructure</c>.
    ///     </para>
    /// </remarks>
    public sealed class VulkanOrchestrator
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Console Logger
        private readonly        ILogger     logger;
        // ═══ Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Vulkan;
        // ═══ Logging Context
        private static readonly string      LogContext  = "VulkanOrchestrator";

        // ═══ Central Module resolution context
        private readonly IModuleContext  moduleContext;
        // ═══ Registry for Module initialization
        private readonly IModuleRegistry moduleRegistry;
        // ═══ 
        private readonly IRuntimeRegistry runtimeRegistry;

        // ═══ Engine services (shared with modules)
        private readonly IEventBus           eventBus;
        private readonly RendererConfig      config;
        private readonly INativeWindowHandle nativeWindowHandle;

        // ═══ Deterministic module execution order — governs both startup and disposal
        private readonly List<IModule> order = new();

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initializes the Vulkan orchestrator with all engine-global services
        ///     injected from the Engine Composition Root.
        /// </summary>
        /// <remarks>
        ///     <c>ModuleContext</c>, <c>ModuleRegistry</c>, and <c>RuntimeRegistry</c>
        ///     are NOT created here. They are owned and managed by the Engine
        ///     Composition Root (<c>EngineOrchestrator</c>) and shared across all
        ///     backend orchestrators.
        /// </remarks>
        /// <param name="logger">Engine-wide logging service.</param>
        /// <param name="moduleContext">
        ///     Engine-global context used by Vulkan modules during the Wire phase.
        /// </param>
        /// <param name="moduleRegistry">
        ///     Engine-global registry used to publish Vulkan modules into the context.
        /// </param>
        /// <param name="runtimeRegistry">
        ///     Engine-global registry used by Vulkan modules to register runtime callbacks.
        /// </param>
        /// <param name="eventBus">Engine event bus (e.g. for swapchain resize events).</param>
        /// <param name="config">Renderer configuration (resolution, VSync, …).</param>
        /// <param name="nativeWindowHandle">Platform-specific handle for surface creation.</param>
        public VulkanOrchestrator(
            ILogger             logger,
            IModuleContext      moduleContext,
            IModuleRegistry     moduleRegistry,
            IRuntimeRegistry    runtimeRegistry,
            IEventBus           eventBus,
            RendererConfig      config,
            INativeWindowHandle nativeWindowHandle
            )
        {
            this.logger             = logger;
            this.moduleContext      = moduleContext;
            this.moduleRegistry     = moduleRegistry;
            this.runtimeRegistry    = runtimeRegistry;
            this.eventBus           = eventBus;
            this.config             = config;
            this.nativeWindowHandle = nativeWindowHandle;
        }

        // ════════════════════════════════════════════════════════════
        // ENTRY POINT — BUILD
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Executes the full Vulkan backend startup pipeline.
        /// </summary>
        /// <remarks>
        ///     Phases execute in strict order:
        ///     <c>RegisterModules → Build → Wire → Validate → Activate</c>.
        ///     After this method returns the Vulkan backend is fully operational.
        /// </remarks>
        public void Build()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Starting Vulkan build pipeline"
            );

            // ═══ Phase 0: Register engine services that modules need
            RegisterEngineServices();

            // ═══ Phase 1: Centralised module registration order.
            // ═══ This is the only place with Vulkan composition knowledge.
            RegisterModules();

            RunBuildPhase();
            RunWirePhase();
            RunValidatePhase();
            RunActivatePhase();
            RunRuntimePhase();

            logger.Info(
                LogCategory,
                LogContext,
                "Vulkan build pipeline complete — backend ready"
            );
        }

        // ════════════════════════════════════════════════════════════
        // ENTRY POINT — DISPOSE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Executes the Vulkan backend shutdown pipeline.
        /// </summary>
        /// <remarks>
        ///     Modules are disposed in REVERSE registration order to respect
        ///     the Vulkan dependency graph:
        ///     <c>VkRenderModule → VkResourceModule → VkSyncModule →
        ///     VkCommandModule → VkPipelineModule → VkSwapchainModule →
        ///     VkDeviceModule → VkCoreModule</c>.
        /// </remarks>
        public void Dispose()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Starting Vulkan dispose pipeline"
            );

            RunDisposePhase();

            logger.Info(
                LogCategory,
                LogContext,
                "Vulkan dispose pipeline complete"
            );
        }

        // ════════════════════════════════════════════════════════════
        // MODULE CONTEXT ACCESS
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Retrieves a registered Vulkan module by concrete type after
        ///     <see cref="Build"/> has completed.
        /// </summary>
        /// <typeparam name="TModule">Concrete Vulkan module type.</typeparam>
        /// <returns>The registered module instance.</returns>
        /// <exception cref="InvalidOperationException">
        ///     Thrown when the module is not registered or
        ///     <see cref="Build"/> has not yet been called.
        /// </exception>
        public TModule Get<TModule>()
            where TModule : class, IModule
            => moduleContext.Get<TModule>();

        // ════════════════════════════════════════════════════════════
        // ENGINE SERVICE REGISTRATION
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Registers engine services into the module context
        ///     so Vulkan modules can resolve them during Wire phase.
        /// </summary>
        /// <remarks>
        ///     This allows modules to access:
        ///     - IEventBus (for VulkanSwapchainModule)
        ///     - RendererConfig (for VulkanSwapchainModule)
        ///     - INativeWindowHandle (for VulkanDeviceModule)
        /// </remarks>
        private void RegisterEngineServices()
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Registering engine services for Vulkan modules"
            );

            // Register services as "pseudo-modules" so modules can resolve them via context
            // Note: This requires IModuleContext to support non-IModule registrations,
            // or we create a separate service context.

            // TODO: Implement service registration mechanism in IModuleContext
            // For now, modules that need these services will receive them via a different mechanism
            // (e.g., constructor injection when they're constructed in RegisterModules)
        }

        // ════════════════════════════════════════════════════════════
        // MODULE REGISTRATION
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Registers all Vulkan modules in their authoritative startup order.
        /// </summary>
        /// <remarks>
        ///     This is the single place that defines both build order and
        ///     (by implication of reversal) dispose order.
        ///     <para>
        ///         Build order:
        ///         VkCoreModule → VkDeviceModule → VkSwapchainModule → VkPipelineModule
        ///         → VkCommandModule → VkSyncModule → VkResourceModule → VkRenderModule.
        ///     </para>
        ///     <para>
        ///         Dispose order is the exact reverse of the above.
        ///     </para>
        /// </remarks>
        private void RegisterModules()
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Registering Vulkan modules"
            );

            Add(new VulkanCoreModule(logger));              // ═══ VkInstance, DebugMessenger

            Add(new VulkanDeviceModule(                     // ═══ Surface, PhysicalDevice, LogicalDevice, Queues
                logger,
                nativeWindowHandle
                )
            );
            Add(new VulkanSwapchainModule(                  // ═══ Swapchain, ImageViews, Framebuffers
                logger,
                eventBus,
                initialWidth: 800u,
                initialHeight: 600u
                )
            );

            Add(new VulkanPipelineModule(logger));          // ═══ RenderPass, Pipeline, PipelineLayout, ShaderModules

            Add(new VulkanCommandModule(logger));           // ═══ CommandPool, CommandBuffers

            Add(new VulkanSynchronizationModule(logger));   // ═══ Semaphores, Fences

            Add(new VulkanResourceModule(logger));          // ═══ Buffers, Images, Mesh resources

            Add(new VulkanRenderModule(logger));            // ═══ Render execution systems

            logger.Debug(
                LogCategory,
                LogContext,
                $"Registered {order.Count} Vulkan modules"
            );
        }

        // ════════════════════════════════════════════════════════════
        // HELPER
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Registers a module into the orchestrator registry
        ///     and preserves deterministic startup order.
        /// </summary>
        private void Add<TModule>(
            TModule module
            )
            where TModule : class, IModule
        {
            moduleRegistry.Register(
                module
            );

            order.Add(
                module
            );
        }

        // ════════════════════════════════════════════════════════════
        // RUN LIFECYCLE PHASES
        // ════════════════════════════════════════════════════════════
        // ════════════════════════════════════════════════════════════
        // BUILD PHASE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Phase 1 — Each module constructs its owned Vulkan resources.
        /// </summary>
        private void RunBuildPhase()
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Running Vulkan module build phase"
            );

            foreach (var module in order)
            {
                if (module is IBuildableModule buildable)
                {
                    buildable.Build();
                }
            }
        }

        // ════════════════════════════════════════════════════════════
        // WIRE PHASE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Phase 2 — Modules resolve cross-module dependencies via the context.
        /// </summary>
        private void RunWirePhase()
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Running Vulkan module wire phase"
            );

            foreach (var module in order)
            {
                if (module is IWireableModule wireable)
                {
                    wireable.Wire(moduleContext);
                }
            }
        }

        // ════════════════════════════════════════════════════════════
        // VALIDATE PHASE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Phase 3 — Modules assert their post-wire runtime integrity.
        /// </summary>
        private void RunValidatePhase()
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Running Vulkan module validate phase"
            );

            foreach (var module in order)
            {
                if (module is IValidatableModule validatable)
                {
                    validatable.Validate();
                }
            }
        }

        // ════════════════════════════════════════════════════════════
        // ACTIVATE PHASE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Phase 4 — Modules enter their runtime-ready state.
        /// </summary>
        private void RunActivatePhase()
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Running Vulkan module activate phase"
            );

            foreach (var module in order)
            {
                if (module is IActivateableModule activateable)
                {
                    activateable.Activate();
                }
            }
        }

        // ════════════════════════════════════════════════════════════
        // RUNTIME PHASE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Phase 5 — Modules register runtime callbacks into the engine loop.
        /// </summary>
        /// <remarks>
        ///     Uses the engine-global <see cref="IRuntimeRegistry"/> injected at
        ///     construction time. The registry is owned by the Engine Composition Root
        ///     and shared across all backend orchestrators.
        /// </remarks>
        private void RunRuntimePhase()
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Running Vulkan module runtime phase"
            );

            foreach (var module in order)
            {
                if (module is IRuntimeModule runtimeModule)
                {
                    runtimeModule.Runtime(runtimeRegistry);
                }
            }
        }

        // ════════════════════════════════════════════════════════════
        // DISPOSE PHASE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Phase 6 (shutdown) — Modules release all owned Vulkan resources
        ///     in REVERSE registration order.
        /// </summary>
        /// <remarks>
        ///     Iterates <c>order</c> from last to first so that modules whose resources
        ///     depend on a prior module's handles are always destroyed before that
        ///     prior module disposes its own handles.
        ///
        ///     <para>
        ///         Disposal sequence:
        ///         VkRenderModule → VkResourceModule → VkSyncModule → VkCommandModule
        ///         → VkPipelineModule → VkSwapchainModule → VkDeviceModule → VkCoreModule.
        ///     </para>
        /// </remarks>
        private void RunDisposePhase()
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Running Vulkan module dispose phase (reverse order)"
            );

            // Ensures all GPU work is finished before starting resource destruction to prevent
            // validation errors from destroying in-use Vulkan objects during shutdown.
            Get<VulkanDeviceModule>()
                .VkDevice
                .WaitIdle();

            for (int i = order.Count - 1; i >= 0; i--)
            {
                if (order[i] is IDisposableModule disposable)
                {
                    logger.Debug(
                        LogCategory,
                        LogContext,
                        $"Disposing module [{i}] '{order[i].Name}'"
                    );

                    disposable.Dispose();
                }
            }
        }
    }
}
