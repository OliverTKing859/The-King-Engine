using Silk.NET.Core.Native;
using Silk.NET.Vulkan;
using System;

namespace TKingEngine.Infrastructure.Graphics.Vulkan.VKInstance
{
    public sealed unsafe class VulkanInstance : IDisposable
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        private readonly Vk vulkanApi;
        private bool isDisposed;

        // ════════════════════════════════════════════════════════════
        // PUBLIC
        // ════════════════════════════════════════════════════════════
        public Instance Handle { get; private set; }

        // ════════════════════════════════════════════════════════════
        // CONSTRUKTOR
        // ════════════════════════════════════════════════════════════
        public VulkanInstance(Vk vkApi)
        {
            this.vulkanApi = vkApi;

            CreateInstance();
        }

        // ════════════════════════════════════════════════════════════
        // CREATE INSTANCE
        // ════════════════════════════════════════════════════════════
        private void CreateInstance()
        {
            nint appNamePtr = SilkMarshal.StringToPtr("Create your Adventure");
            nint engineNamePtr = SilkMarshal.StringToPtr("TKing Engine");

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
                    EnabledExtensionCount = 0,
                    PpEnabledExtensionNames = null
                };

                Result result = vulkanApi.CreateInstance(in createInfo, null, out Instance instance);

                if (result != Result.Success)
                    throw new Exception($"VK Instance failed: {result}");

                Handle = instance;
            }

            finally
            {
                SilkMarshal.Free(appNamePtr);
                SilkMarshal.Free(engineNamePtr);
            }
        }

        // ════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════
        public void Dispose()
        {
            if (isDisposed) return;

            vulkanApi.DestroyInstance(Handle, null);
            Handle = default;
            isDisposed = true;
        }
    }
}
