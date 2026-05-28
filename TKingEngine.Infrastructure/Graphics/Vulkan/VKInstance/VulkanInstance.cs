using Silk.NET.Core.Native;
using Silk.NET.Vulkan;

using System;
using TKingEngine.Infrastructure.Graphics.Vulkan.VKExtensions;
using TKingEngine.Infrastructure.Graphics.Vulkan.VKValidation;

namespace TKingEngine.Infrastructure.Graphics.Vulkan.VKInstance
{
    /// <summary>
    /// 
    /// </summary>
    public sealed unsafe class VulkanInstance : IDisposable
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══
        private readonly Vk vulkanApi;
        // ═══
        private bool isDisposed;

        // ════════════════════════════════════════════════════════════
        // PUBLIC
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// 
        /// </summary>
        public Instance Handle { get; private set; }

        // ════════════════════════════════════════════════════════════
        // CONSTRUKTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// 
        /// </summary>
        /// <param name="vulkanApi"></param>
        public VulkanInstance(Vk vulkanApi)
        {
            this.vulkanApi = vulkanApi;

            CreateInstance();
        }

        // ════════════════════════════════════════════════════════════
        // CREATE INSTANCE
        // ════════════════════════════════════════════════════════════
        private void CreateInstance()
        {
            nint appNamePtr = SilkMarshal.StringToPtr("Create your Adventure");
            nint engineNamePtr = SilkMarshal.StringToPtr("TKing Engine");

            bool validationSupported = ValidationLayers.AreSupported(vulkanApi);

            byte** extensionPtr = VulkanExtensions.ToPointerArray(
                VulkanExtensions.InstanceExtensions);

            byte** validatePtr = validationSupported
                ? VulkanExtensions.ToPointerArray(ValidationLayers.Enabled)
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
                        ? (uint)ValidationLayers.Enabled.Length
                        : 0,

                    PpEnabledLayerNames = validatePtr
                };

                Result result = vulkanApi.CreateInstance(in createInfo, null, out Instance instance);

                if (result != Result.Success)
                {
                    throw new InvalidOperationException(
                        $"Failed to create Vulkan instance: {result}");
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
                        ValidationLayers.Enabled.Length
                    );
                }
            }
        }

        // ════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// 
        /// </summary>
        public void Dispose()
        {
            if (isDisposed) return;

            vulkanApi.DestroyInstance(Handle, null);
            Handle = default;

            isDisposed = true;
        }
    }
}
