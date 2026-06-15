using Silk.NET.Core.Native;
using Silk.NET.Vulkan;

using System;

using TKingEngine.Abstractions.Engine.Infrastructure.Logger;

using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkCoreModule.VkExtensionsSubModule;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkCoreModule.VkValidationSubModule;

namespace TKingEngine.Infrastructure.Graphics.API.Vulkan.VkCoreModule.VkInstanceSubModule
{
    /// <summary>
    ///     Creates and manages the native Vulkan <c>Instance</c>.
    ///
    ///     The instance represents the root Vulkan object and is responsible
    ///     for enabling instance-level extensions, validation layers,
    ///     and application metadata required by the Vulkan runtime.
    ///
    ///     This class owns the native instance handle and releases it
    ///     when disposed.
    /// </summary>
    public sealed unsafe class VulkanInstance : IDisposable
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Console Logger
        private readonly        ILogger     logger;
        // ═══ Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Vulkan;
        // ═══ Logging Context
        private static readonly string      LogContext  = "Instance";

        // ═══ Silk.NET Vulkan API reference
        private readonly Vk vkApi;

        // ═══ Disposal guard
        private bool isDisposed;

        // ════════════════════════════════════════════════════════════
        // PUBLIC / PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Gets the native Vulkan <c>Instance</c> handle owned by this instance.
        ///     Valid until <see cref="Dispose"/> is called.
        /// </summary>
        public Instance Handle { get; private set; }

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initializes a new instance of the <see cref="VulkanInstance"/> class,
        ///     enabling all required extensions and validation layers if supported.
        /// </summary>
        /// <param name="vkApi">The Silk.NET Vulkan API entry point.</param>
        /// <param name="logger">The engine logger used for diagnostics.</param>
        public VulkanInstance(
            Vk      vkApi,
            ILogger logger
            )
        {
            this.vkApi  = vkApi;
            this.logger = logger;

            CreateInstance();

            logger.Info(
                LogCategory,
                LogContext,
                "Vulkan Instance created successfully."
            );
        }

        // ════════════════════════════════════════════════════════════
        // CREATE INSTANCE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Creates the native Vulkan instance and enables all required
        ///     instance extensions and supported validation layers.
        /// </summary>
        /// <exception cref="InvalidOperationException">
        ///     Thrown when Vulkan instance creation fails.
        /// </exception>
        private void CreateInstance()
        {
            // ═══ Convert managed strings to unmanaged UTF-8 memory for Vulkan
            nint appNamePtr    = SilkMarshal.StringToPtr("Create your Adventure");
            nint engineNamePtr = SilkMarshal.StringToPtr("TKing Engine");

            // ═══ Enable validation layers only when supported by the runtime
            bool validationSupported = VulkanValidationLayers.AreSupported(vkApi);

            // ═══ Build unmanaged extension name array required by Vulkan
            byte** extensionPtr = VulkanExtensions.ToPointerArray(
                VulkanExtensions.InstanceExtensions
            );

            // ═══ Build unmanaged validation layer array when available
            byte** validatePtr = validationSupported
                ? VulkanExtensions.ToPointerArray(VulkanValidationLayers.Enabled)
                : null;

            try
            {
                // ═══ Describe the application and engine to the Vulkan runtime
                ApplicationInfo appInfo = new()
                {
                    SType            = StructureType.ApplicationInfo,
                    PApplicationName = (byte*)appNamePtr.ToPointer(),
                    PEngineName      = (byte*)engineNamePtr.ToPointer(),
                    ApiVersion       = Vk.Version13
                };

                // ═══ Configure instance creation parameters
                InstanceCreateInfo createInfo = new()
                {
                    SType                   = StructureType.InstanceCreateInfo,
                    PApplicationInfo        = &appInfo,

                    EnabledExtensionCount   =
                        (uint)VulkanExtensions.InstanceExtensions.Length,

                    PpEnabledExtensionNames = extensionPtr,

                    EnabledLayerCount       = validationSupported
                        ? (uint)VulkanValidationLayers.Enabled.Length
                        : 0,

                    PpEnabledLayerNames     = validatePtr
                };

                Result result = vkApi.CreateInstance(
                    in createInfo,
                    null,
                    out Instance instance
                    );

                if (result != Result.Success)
                {
                    logger.Error(
                        LogCategory,
                        LogContext,
                        $"Failed to create Vulkan instance. Result: {result}"
                    );

                    throw new InvalidOperationException(
                        $"{LogCategory}:{LogContext} Failed to create Vulkan instance: {result}"
                    );
                }

                Handle = instance;

                logger.Debug(
                    LogCategory,
                    LogContext,
                    $"VkInstance created | ValidationLayers: {validationSupported}"
                );
            }

            finally
            {
                SilkMarshal.Free(appNamePtr);
                SilkMarshal.Free(engineNamePtr);

                VulkanExtensions.FreePointerArray(
                    extensionPtr,
                    VulkanExtensions.InstanceExtensions.Length);

                if (validatePtr != null)
                {
                    VulkanExtensions.FreePointerArray(
                        validatePtr,
                        VulkanValidationLayers.Enabled.Length
                    );
                }
            }
        }

        // ════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Dispose()
        {
            if (isDisposed)
                return;

            // ═══ Destroy the native Vulkan instance
            vkApi.DestroyInstance(
                Handle,
                null
            );

            Handle = default;

            isDisposed = true;

            logger.Debug(
                LogCategory,
                LogContext,
                "Vulkan Instance destroyed."
            );
        }
    }
}
