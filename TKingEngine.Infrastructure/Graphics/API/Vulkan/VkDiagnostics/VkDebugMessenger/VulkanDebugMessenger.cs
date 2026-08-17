using Silk.NET.Core.Native;
using Silk.NET.Vulkan;
using Silk.NET.Vulkan.Extensions.EXT;

using System;
using System.Collections.Generic;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

namespace TKingEngine.Infrastructure.Graphics.API.Vulkan.VkDiagnostics.VkDebugMessenger
{
    /// <summary>
    ///     ⚠️ Manages the complete lifecycle of the Vulkan debug messenger, including native callback registration, message routing and resource cleanup via VK_EXT_debug_utils.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Captures general diagnostic messages, validation errors, performance warnings and runtime events emitted by the Vulkan validation layers.
    ///     </para>
    ///     <para>
    ///         ⚠️ <i>Constraints:</i> Must maintain the pinned native callback delegate in memory
    ///         throughout its entire operational lifetime to prevent garbage collection sweeps.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="ILogger"/>
    ///         <seealso cref="ExtDebugUtils"/>
    ///         <seealso cref="DebugUtilsMessengerEXT"/>
    ///     </para>
    /// </remarks>
    internal sealed unsafe class VulkanDebugMessenger : IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console logger instance used for forwarding diagnostics.</i></summary>
        private readonly        ILogger     logger;
        /// <summary>📦 <i>Log category assigned to Vulkan diagnostics.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Vulkan;
        /// <summary>🧭 <i>Log context string identifying debug messenger output.</i></summary>
        private static readonly string      LogContext  = "DebugMessenger";

        /// <summary>🛠️ <i>Silk.NET Vulkan API function entry reference.</i></summary>
        private readonly Vk       vkApi;
        /// <summary>🪢 <i>Active Vulkan instance handle bound to the messenger.</i></summary>
        private readonly Instance vkInstance;

        /// <summary>🎆 <i>Pinned native delegate reference kept alive to prevent garbage collection.</i></summary>
        private readonly DebugUtilsMessengerCallbackFunctionEXT callbackDelegate;
        /// <summary>🗃️ <i>Loaded EXT_debug_utils extension wrapper instance.</i></summary>
        private readonly ExtDebugUtils                          debugUtilsExtension;

        /// <summary>⚠️ <i>Native handle pointing to the active Vulkan debug messenger.</i></summary>
        private DebugUtilsMessengerEXT handle;

        /// <summary>🔽 <i>Disposal status flag preventing redundant unbinding calls.</i></summary>
        private bool isDisposed;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="VulkanDebugMessenger"/> class
        ///     and registers the native diagnostic callback with the Vulkan instance.
        /// </summary>
        /// <remarks>
        ///     Resolves the <c>VK_EXT_debug_utils</c> extension instance and automatically
        ///     executes internal messenger creation.
        /// </remarks>
        /// <param name="vkApi">🛠️ <i>The Silk.NET Vulkan API entry point.</i></param>
        /// <param name="vkInstance">🪢 <i>The active Vulkan instance handle.</i></param>
        /// <param name="logger">🖨️ <i>Engine logger used to process diagnostic events.</i></param>
        /// <exception cref="InvalidOperationException">
        ///     Thrown when <c>VK_EXT_debug_utils</c> is missing or native creation fails.
        /// </exception>
        public VulkanDebugMessenger(
            Vk       vkApi,
            Instance vkInstance,
            ILogger  logger
            )
        {
            this.vkApi      = vkApi;
            this.vkInstance = vkInstance;

            this.logger     = logger;

            // ═══ Keep delegate alive for full lifetime
            callbackDelegate = DebugCallback;

            if (!vkApi.TryGetInstanceExtension(
                vkInstance,
                out debugUtilsExtension!
                ))
            {
                logger.Error(
                    LogCategory,
                    LogContext,
                    "VK_EXT_debug_utils extension is missing."
                );

                throw new InvalidOperationException(
                $"{LogCategory}:{LogContext} VK_EXT_debug_utils extension is not available on this Vulkan instance."
                );
            }

            CreateMessenger();
            
            logger.Info(
                LogCategory,
                LogContext,
                "Vulkan debug messenger initialized successfully."
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CREATE MESSENGER
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     ⚙️ Configures creation structures and allocates the native messenger handle.
        /// </summary>
        private void CreateMessenger()
        {
            // ═══ Configure severity levels and message categories
            DebugUtilsMessengerCreateInfoEXT createInfo = new()
            {
                SType = StructureType.DebugUtilsMessengerCreateInfoExt,

                // ═══ Receive informational, warning, and error messages
                MessageSeverity = DebugUtilsMessageSeverityFlagsEXT.InfoBitExt
                    | DebugUtilsMessageSeverityFlagsEXT.WarningBitExt
                    | DebugUtilsMessageSeverityFlagsEXT.ErrorBitExt,

                // ═══ Receive general, validation, and performance diagnostics
                MessageType = DebugUtilsMessageTypeFlagsEXT.GeneralBitExt
                    | DebugUtilsMessageTypeFlagsEXT.ValidationBitExt
                    | DebugUtilsMessageTypeFlagsEXT.PerformanceBitExt,

                PfnUserCallback = new(callbackDelegate)
            };

            Result result = debugUtilsExtension.CreateDebugUtilsMessenger(
                vkInstance,
                in createInfo,
                null,
                out handle
                );

            if (result is not Result.Success)
            {
                logger.Error(
                    LogCategory,
                    LogContext,
                    $"Failed to create debug messenger: {result}"
                );

                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} Failed to create Vulkan debug messenger. Result: {result}"
                );
            }

            logger.Debug(
                LogCategory,
                LogContext,
                "Debug messenger created."
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DEBUG CALL BACK
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     👋 Receives diagnostic events directly from the Vulkan runtime and forwards them to the engine logging infrastructure.
        /// </summary>
        private uint DebugCallback(
            DebugUtilsMessageSeverityFlagsEXT   severity,
            DebugUtilsMessageTypeFlagsEXT       type,
            DebugUtilsMessengerCallbackDataEXT* callbackData,
            void*                               userData
            )
        {
            string message = SilkMarshal.PtrToString((nint)callbackData->PMessage) ?? string.Empty;

            List<string> categories = [];

            if (type.HasFlag(DebugUtilsMessageTypeFlagsEXT.ValidationBitExt))
                categories.Add("VALIDATION");

            if (type.HasFlag(DebugUtilsMessageTypeFlagsEXT.PerformanceBitExt))
                categories.Add("PERFORMANCE");

            if (type.HasFlag(DebugUtilsMessageTypeFlagsEXT.GeneralBitExt))
                categories.Add("GENERAL");

            string category = categories.Count > 0
                ? string.Join("|", categories) : "UNKNOWN";

            // ═══ Route to the appropriate log level based on Vulkan severity
            if (severity.HasFlag(DebugUtilsMessageSeverityFlagsEXT.ErrorBitExt))
            {
                logger.Error(
                    LogCategory,
                    $"{LogContext}:{category}",
                    message
                );
            }
            else if (severity.HasFlag(DebugUtilsMessageSeverityFlagsEXT.WarningBitExt))
            {
                logger.Warn(
                    LogCategory,
                    $"{LogContext}:{category}",
                    message
                );
            }
            else
            {
                logger.Info(
                    LogCategory,
                    $"{LogContext}:{category}",
                    message
                );
            }

            return Vk.False;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧹 Destroys the native Vulkan debug messenger, releases the loaded debug-utils extension and performs final cleanup of native resources.
        /// </summary>
        /// <remarks>
        ///     Ensures clean teardown of native hooks during application shutdown or driver reset.
        /// </remarks>
        public void Dispose()
        {
            if (isDisposed)
                return;

            // ═══ Destroy the native debug messenger if it was created
            if (handle.Handle != 0)
            {
                debugUtilsExtension.DestroyDebugUtilsMessenger(
                    vkInstance,
                    handle,
                    null
                );
            }

            debugUtilsExtension.Dispose();

            handle     = default;
            isDisposed = true;

            logger.Debug(
                LogCategory,
                LogContext,
                "Debug messenger destroyed."
            );
        }
    }
}
 