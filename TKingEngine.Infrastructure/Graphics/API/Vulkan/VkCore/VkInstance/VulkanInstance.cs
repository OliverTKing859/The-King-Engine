using Silk.NET.Core.Native;
using Silk.NET.Vulkan;

using System;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkCore.VkExtensions;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkDiagnostics.VkValidation;

namespace TKingEngine.Infrastructure.Graphics.API.Vulkan.VkCore.VkInstance
{
    /// <summary>
    ///     🪢 Creates, owns and manages the lifetime of the native Vulkan <see cref="Instance"/> handle.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The instance represents the root Vulkan object and is responsible for enabling instance-level extensions,
    ///         validation layers, and application metadata required by the Vulkan runtime.
    ///     </para>
    ///     <para>
    ///         ⚠️ <b>Einschränkungen:</b>
    ///         <list type="bullet">
    ///             <item><description>🔒 Internally Synchronized: Unmanaged memory allocation occurs during initialization.</description></item>
    ///             <item><description>🧹 Owns the Vulkan <see cref="Instance"/> handle and temporarily allocates unmanaged memory during creation.</description></item>
    ///         </list>
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="Vk"/>
    ///         <seealso cref="VulkanExtensions"/>
    ///         <seealso cref="VulkanValidationLayers"/>
    ///         <seealso cref="IDisposable"/>
    ///     </para>
    /// </remarks>
    internal sealed unsafe class VulkanInstance : IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console Logger.</i></summary>
        private readonly        ILogger     logger;
        /// <summary>📦 <i>Logging Category.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Vulkan;
        /// <summary>🧭 <i>Logging Context.</i></summary>
        private static readonly string      LogContext  = "Instance";

        /// <summary>🛠️ <i>Silk.NET Vulkan API entry point reference.</i></summary>
        private readonly Vk vkApi;

        /// <summary>🔽 <i>Disposal status guard flag.</i></summary>
        private bool isDisposed;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🪢 Gets the native Vulkan Instance handle owned by this object.</summary>
        public Instance Handle { get; private set; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="VulkanInstance"/> class, enabling all required extensions and validation layers.
        /// </summary>
        /// <param name="vkApi">🛠️ <i>The Silk.NET Vulkan API entry point.</i></param>
        /// <param name="logger">🖨️ <i>The engine logger used for diagnostics.</i></param>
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

        // ════════════════════════════════════════════════════════════════════════════════
        // CREATE INSTANCE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🏗️ Creates the native Vulkan Instance using the configured instance extensions and all supported validation layers.
        /// </summary>
        /// <exception cref="InvalidOperationException">💥 Thrown when Vulkan instance creation fails.</exception>
        private void CreateInstance()
        {
            // ═══ Convert managed strings to unmanaged UTF-8 memory for Vulkan
            nint appNamePtr    = SilkMarshal.StringToPtr("Create your Adventure");
            nint engineNamePtr = SilkMarshal.StringToPtr("TKing Engine");

            // ═══ Enable validation layers only when supported by the runtime
            bool validationSupported = VulkanValidationLayers.AreSupported(vkApi);

            // ═══ Build unmanaged extension name array required by Vulkan
            byte** extensionPtr = VulkanExtensions.ToPointerArray(VulkanExtensions.InstanceExtensions);

            // ═══ Build unmanaged validation layer array when available
            byte** validatePtr = validationSupported
                ? VulkanExtensions.ToPointerArray(VulkanValidationLayers.Enabled) : null;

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

                    EnabledExtensionCount   = (uint)VulkanExtensions.InstanceExtensions.Length,

                    PpEnabledExtensionNames = extensionPtr,

                    EnabledLayerCount       = validationSupported ? (uint)VulkanValidationLayers.Enabled.Length : 0,

                    PpEnabledLayerNames     = validatePtr
                };

                Result result = vkApi.CreateInstance(
                    in           createInfo,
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

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧹 Destroys the owned Vulkan Instance handle.
        /// </summary>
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
