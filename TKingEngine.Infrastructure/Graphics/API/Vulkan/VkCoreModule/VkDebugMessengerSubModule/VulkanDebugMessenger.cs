using Silk.NET.Core.Native;
using Silk.NET.Vulkan;
using Silk.NET.Vulkan.Extensions.EXT;

using System;
using System.Collections.Generic;

using TKingEngine.Abstractions.Engine.Infrastructure.Logger;

namespace TKingEngine.Infrastructure.Graphics.API.Vulkan.VkCoreModule.VkDebugMessengerSubModule
{
    /// <summary>
    ///     Creates and manages a Vulkan debug messenger using
    ///     <c>VK_EXT_debug_utils</c>.
    ///
    ///     The messenger receives validation, performance,
    ///     and general diagnostic messages from the Vulkan runtime
    ///     and forwards them to the engine logging system.
    /// </summary>
    public sealed unsafe class VulkanDebugMessenger : IDisposable
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Console Logger
        private readonly        ILogger     logger;
        // ═══ Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Vulkan;
        // ═══ Logging Context
        private static readonly string      LogContext  = "DebugMessenger";

        // ═══ Silk.NET Vulkan API reference
        private readonly Vk       vkApi;
        // ═══ Native Vulkan instance handle
        private readonly Instance vkInstance;

        // ═══ Pinned delegate – must stay alive as long as the messenger exists
        private readonly DebugUtilsMessengerCallbackFunctionEXT callbackDelegate;
        // ═══ Loaded EXT debug utils extension wrapper
        private readonly ExtDebugUtils                          debugUtilsExtension;

        // ═══ Native debug messenger handle
        private DebugUtilsMessengerEXT handle;

        // ═══ Disposed guard
        private bool isDisposed;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initializes a new <see cref="VulkanDebugMessenger"/> and registers
        ///     the debug callback with the Vulkan runtime.
        /// </summary>
        /// <param name="vkApi">The Silk.NET Vulkan API entry point.</param>
        /// <param name="vkInstance">The active Vulkan instance.</param>
        /// <param name="logger">The engine logger used to forward validation messages.</param>
        ///     <exception cref="InvalidOperationException">
        ///     Thrown when <c>VK_EXT_debug_utils</c> is not available or messenger creation fails.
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

        // ════════════════════════════════════════════════════════════
        // PRIVATE METHODS
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Creates and registers the Vulkan debug messenger
        ///     using the <c>VK_EXT_debug_utils</c> extension.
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

        // ════════════════════════════════════════════════════════════
        // CALLBACK
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Native Vulkan debug callback invoked by the Vulkan runtime.
        ///     Routes validation, performance, and diagnostic messages
        ///     to the engine logger using the appropriate log level.
        /// </summary>
        private uint DebugCallback(
            DebugUtilsMessageSeverityFlagsEXT   severity,
            DebugUtilsMessageTypeFlagsEXT       type,
            DebugUtilsMessengerCallbackDataEXT* callbackData,
            void* userData
            )
        {
            string message =
                SilkMarshal.PtrToString((nint)callbackData->PMessage)
                ?? string.Empty;

            List<string> categories = [];

            if (type.HasFlag(DebugUtilsMessageTypeFlagsEXT.ValidationBitExt))
            {
                categories.Add("VALIDATION");
            }

            if (type.HasFlag(DebugUtilsMessageTypeFlagsEXT.PerformanceBitExt))
            {
                categories.Add("PERFORMANCE");
            }

            if (type.HasFlag(DebugUtilsMessageTypeFlagsEXT.GeneralBitExt))
            {
                categories.Add("GENERAL");
            }

            string category = categories.Count > 0
                ? string.Join("|", categories)
                : "UNKNOWN";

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

        // ════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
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
 