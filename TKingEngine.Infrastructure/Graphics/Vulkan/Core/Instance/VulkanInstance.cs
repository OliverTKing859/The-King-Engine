using Silk.NET.Core.Native;
using Silk.NET.Vulkan;

using System;
using TKingEngine.Abstractions.Engine.Infrastructure.Logger;
using TKingEngine.Infrastructure.Graphics.Vulkan.Core.Extensions;
using TKingEngine.Infrastructure.Graphics.Vulkan.Core.Validation;

namespace TKingEngine.Infrastructure.Graphics.Vulkan.Core.Instance
{
    /// <summary>
    /// Creates and manages the native Vulkan instance (<c>Instance</c>).
    /// Configures application metadata, enabled instance extensions, and optional
    /// validation layers. Implements <see cref="IDisposable"/> to release the
    /// instance handle when no longer needed.
    /// </summary>
    public sealed unsafe class VulkanInstance : IDisposable
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Silk.NET Vulkan API reference
        private readonly Vk vkApi;

        // ═══ Engine logger
        private readonly ILogger logger;

        // ═══ Disposal guard
        private bool isDisposed;

        // ════════════════════════════════════════════════════════════
        // PUBLIC PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Gets the native Vulkan instance handle.
        /// </summary>
        public Silk.NET.Vulkan.Instance Handle { get; private set; }

        // ════════════════════════════════════════════════════════════
        // CONSTRUKTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Initializes a new instance of the <see cref="VulkanInstance"/> class,
        /// enabling all required extensions and validation layers if supported.
        /// </summary>
        /// <param name="vkApi">The Silk.NET Vulkan API entry point.</param>
        /// <param name="logger">The engine logger used for diagnostics.</param>
        public VulkanInstance(Vk vkApi, ILogger logger)
        {
            this.vkApi = vkApi;
            this.logger = logger;

            CreateInstance();

            logger.Info("VULKAN:Instance",
                "Vulkan Instance created successfully."
            );
        }

        // ════════════════════════════════════════════════════════════
        // CREATE INSTANCE
        // ════════════════════════════════════════════════════════════
        private void CreateInstance()
        {
            nint appNamePtr = SilkMarshal.StringToPtr("Create your Adventure");
            nint engineNamePtr = SilkMarshal.StringToPtr("TKing Engine");

            bool validationSupported = VulkanValidationLayers.AreSupported(vkApi);

            byte** extensionPtr = VulkanExtensions.ToPointerArray(
                VulkanExtensions.InstanceExtensions
            );

            byte** validatePtr = validationSupported
                ? VulkanExtensions.ToPointerArray(VulkanValidationLayers.Enabled)
                : null;

            try
            {
                ApplicationInfo appInfo = new()
                {
                    SType = StructureType.ApplicationInfo,
                    PApplicationName = (byte*)appNamePtr.ToPointer(),
                    PEngineName = (byte*)engineNamePtr.ToPointer(),
                    ApiVersion = Vk.Version13
                };

                InstanceCreateInfo createInfo = new()
                {
                    SType = StructureType.InstanceCreateInfo,
                    PApplicationInfo = &appInfo,

                    EnabledExtensionCount =
                        (uint)VulkanExtensions.InstanceExtensions.Length,

                    PpEnabledExtensionNames = extensionPtr,

                    EnabledLayerCount =
                        validationSupported
                        ? (uint)VulkanValidationLayers.Enabled.Length
                        : 0,

                    PpEnabledLayerNames = validatePtr
                };

                Result result = vkApi.CreateInstance(
                    in createInfo,
                    null,
                    out Silk.NET.Vulkan.Instance instance
                    );

                if (result != Result.Success)
                {
                    logger.Error("VULKAN:Instance",
                        $"Failed to create Vulkan instance. Result: {result}"
                    );

                    throw new InvalidOperationException(
                        $"Failed to create Vulkan instance: {result}"
                    );
                }

                Handle = instance;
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
            if (isDisposed) return;

            vkApi.DestroyInstance(Handle, null);
            Handle = default;

            isDisposed = true;

            logger.Debug("VULKAN:Instance",
                "Vulkan Instance destroyed."
            );
        }
    }
}
