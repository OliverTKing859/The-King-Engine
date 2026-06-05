using Silk.NET.Core.Native;
using Silk.NET.Vulkan;
using Silk.NET.Vulkan.Extensions.EXT;

using System;
using System.Collections.Generic;

using TKingEngine.Abstractions.Engine.Infrastructure.Logger;

namespace TKingEngine.Infrastructure.Graphics.Vulkan.Core.DebugMessenger
{
    /// <summary>
    /// Creates and manages a Vulkan debug messenger using <c>VK_EXT_debug_utils</c>.
    /// Routes Vulkan validation messages to the engine logger.
    /// </summary>
    public sealed unsafe class VulkanDebugMessenger : IDisposable
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Silk.NET Vulkan API reference
        private readonly Vk vkApi;
        // ═══ Native Vulkan instance handle
        private readonly Silk.NET.Vulkan.Instance vkInstance;

        // ═══ Pinned delegate – must stay alive as long as the messenger exists
        private readonly DebugUtilsMessengerCallbackFunctionEXT callbackDelegate;
        // ═══ Loaded EXT debug utils extension wrapper
        private readonly ExtDebugUtils debugUtilsExtension;

        // ═══ Native debug messenger handle
        private DebugUtilsMessengerEXT handle;

        // ═══ Engine logger for routing validation output
        private readonly ILogger logger;
        // ═══ Disposed guard
        private bool isDisposed;

        // ════════════════════════════════════════════════════════════
        // CONSTRUKTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Initializes a new <see cref="VulkanDebugMessenger"/> and registers
        /// the debug callback with the Vulkan runtime.
        /// </summary>
        /// <param name="vkApi">The Silk.NET Vulkan API entry point.</param>
        /// <param name="vkInstance">The active Vulkan instance.</param>
        /// <param name="logger">The engine logger used to forward validation messages.</param>
        /// <exception cref="InvalidOperationException">
        /// Thrown when <c>VK_EXT_debug_utils</c> is not available or messenger creation fails.
        /// </exception>
        public VulkanDebugMessenger(Vk vkApi, Silk.NET.Vulkan.Instance vkInstance, ILogger logger)
        {
            this.vkApi = vkApi;
            this.vkInstance = vkInstance;

            this.logger = logger;

            // ═══ Keep delegate alive for full lifetime
            callbackDelegate = DebugCallback;

            if (!vkApi.TryGetInstanceExtension(vkInstance, out debugUtilsExtension!))
            {
                logger.Error("VULKAN:DebugMessenger",
                    "VK_EXT_debug_utils extension is missing."
                );

                throw new InvalidOperationException(
                "VK_EXT_debug_utils extension is not available on this Vulkan instance."
                );
            }

            CreateMessenger();
        }

        // ════════════════════════════════════════════════════════════
        // PRIVATE METHODS
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Registers the debug messenger with the Vulkan runtime.
        /// </summary>
        private void CreateMessenger()
        {
            DebugUtilsMessengerCreateInfoEXT createInfo = new()
            {
                SType = StructureType.DebugUtilsMessengerCreateInfoExt,

                MessageSeverity =
                    DebugUtilsMessageSeverityFlagsEXT.InfoBitExt    |
                    DebugUtilsMessageSeverityFlagsEXT.WarningBitExt |
                    DebugUtilsMessageSeverityFlagsEXT.ErrorBitExt,

                MessageType =
                    DebugUtilsMessageTypeFlagsEXT.GeneralBitExt    |
                    DebugUtilsMessageTypeFlagsEXT.ValidationBitExt |
                    DebugUtilsMessageTypeFlagsEXT.PerformanceBitExt,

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
                logger.Error("VULKAN:DebugMessenger",
                    $"Failed to create debug messenger: {result}"
                );

                throw new InvalidOperationException(
                    $"Failed to create Vulkan debug messenger. Result: {result}"
                );
            }

            logger.Debug("VULKAN:DMessenger",
                "Debug messenger created."
            );
        }

        // ════════════════════════════════════════════════════════════
        // CALLBACK
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Native Vulkan debug callback. Routes messages by severity to the engine logger.
        /// </summary>
        /// <returns>Always returns <see cref="Vk.False"/> per Vulkan specification.</returns>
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
                logger.Error($"VULKAN:{category}",
                    message
                );
            }
            else if (severity.HasFlag(DebugUtilsMessageSeverityFlagsEXT.WarningBitExt))
            {
                logger.Warn($"VULKAN:{category}",
                    message
                );
            }
            else
            {
                logger.Info($"VULKAN:{category}",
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

            if (handle.Handle != 0)
            {
                debugUtilsExtension.DestroyDebugUtilsMessenger(
                    vkInstance,
                    handle,
                    null
                );
            }

            debugUtilsExtension.Dispose();

            handle = default;
            isDisposed = true;

            logger.Debug("VULKAN:DMessenger",
                "Debug messenger destroyed."
            );
        }
    }
}
 