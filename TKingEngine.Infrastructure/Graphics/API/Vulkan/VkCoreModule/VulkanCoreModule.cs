using System;

using TKingEngine.Abstractions.Engine.Core.Modules;
using TKingEngine.Abstractions.Engine.Core.Modules.Context;
using TKingEngine.Abstractions.Engine.Core.Runtime.Cycle;
using TKingEngine.Abstractions.Engine.Core.Runtime.Registry;
using TKingEngine.Abstractions.Engine.Infrastructure.Logger;

using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkDeviceModule.VkContextSubModule;

namespace TKingEngine.Infrastructure.Graphics.API.Vulkan.VkCoreModule
{
    /// <summary>
    ///     Vulkan core module responsible for the Vulkan instance
    ///     and the debug validation messenger.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <see cref="VulkanCoreModule"/> is the root of the Vulkan resource hierarchy.
    ///         All other modules depend, directly or transitively, on the
    ///         <c>VkInstance</c> this module creates.
    ///     </para>
    ///
    ///     <para>
    ///         Owned resources:
    ///         <list type="bullet">
    ///             <item><description>VkInstance</description></item>
    ///             <item><description>DebugUtilsMessenger (validation layers)</description></item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///         Registration order: 1 of 8.  Disposed last (order index 0).
    ///     </para>
    /// </remarks>
    internal sealed class VulkanCoreModule :
        IModule,
        IBuildableModule,
        IWireableModule,
        IValidatableModule,
        IActivateableModule,
        IRuntimeModule,
        IDisposableModule
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Console Logger
        private readonly        ILogger     logger;
        // ═══ Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Vulkan;
        // ═══ Logging Context
        private static readonly string      LogContext  = "CoreModule";

        // ═══ Owned: Vulkan instance + API entry point
        private VulkanContext vkContext = null!;

        // ════════════════════════════════════════════════════════════
        // PUBLIC API
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public string Name => "VkCore";

        /// <summary>
        /// 
        /// </summary>
        public VulkanContext VkContext => vkContext;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initialises the core Vulkan module.
        /// </summary>
        /// <param name="logger">Engine-wide logger.</param>
        public VulkanCoreModule(
            ILogger logger
            )
        {
            this.logger = logger;

            logger.Debug(
                LogCategory,
                LogContext,
                "VkCoreModule constructed"
            );
        }

        // ════════════════════════════════════════════════════════════
        // LIFECYCLE
        // ════════════════════════════════════════════════════════════
        // ════════════════════════════════════════════════════════════
        // BUILD
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Creates the <c>VkInstance</c> and attaches the debug validation messenger.
        /// </summary>
        public void Build()
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Build phase started"
            );

            vkContext = new VulkanContext(logger);

            logger.Info(
                LogCategory,
                LogContext,
                "Build phase completed"
            );
        }

        // ════════════════════════════════════════════════════════════
        // WIRE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Wires module dependencies.
        ///     <see cref="VulkanCoreModule"/> has no upstream dependencies.
        /// </summary>
        public void Wire(
            IModuleContext context
            )
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Wire phase skipped (no upstream dependencies)"
            );
        }

        // ════════════════════════════════════════════════════════════
        // VALIDATE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Validates that the Vulkan instance was successfully created.
        /// </summary>
        public void Validate()
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Validate phase started"
            );

            ArgumentNullException.ThrowIfNull(vkContext, nameof(vkContext));

            logger.Info(
                LogCategory,
                LogContext,
                "Validate phase completed"
            );
        }

        // ════════════════════════════════════════════════════════════
        // ACTIVATE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Activates the core module.
        ///     <see cref="VulkanCoreModule"/> requires no deferred activation.
        /// </summary>
        public void Activate()
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Activate phase skipped (no deferred activation)"
            );
        }

        // ════════════════════════════════════════════════════════════
        // RUNTIME
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// 
        /// </summary>
        public void Runtime(
            IRuntimeRegistry registry
            )
        {
            // ???
        }

        // ════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Destroys the debug messenger then the Vulkan instance.
        /// </summary>
        /// <remarks>
        ///     This is the last module to be disposed; the instance must outlive
        ///     every Vulkan handle created from it.
        /// </remarks>
        public void Dispose()
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Disposing started"
            );

            vkContext?.Dispose();  // ═══ destroys DebugMessenger then VkInstance

            logger.Info(
                LogCategory,
                LogContext,
                "Dispose phase completed"
            );
        }

    }
}
