using Silk.NET.Core.Native;

namespace TKingEngine.Infrastructure.Graphics.Vulkan.VKExtensions
{
    public static class VulkanExtensions
    {
        public static readonly string[] InstanceExtensions =
        [
            "VK_KHR_surface",
            "VK_KHR_win32_surface",
            "VK_EXT_debug_utils"
        ];

        public static unsafe byte** ToPointerArray(string[] extensions)
        {
            int size = extensions.Length * sizeof(byte*);
            byte** ptr = (byte**)SilkMarshal.Allocate(size);

            for (int i = 0; i < extensions.Length; i++)
            {
                ptr[i] = (byte*)SilkMarshal.StringToPtr(extensions[i]);
            }

            return ptr;
        }

        public static unsafe void FreePointerArray(byte** ptr, int length)
        {
            for (int i = 0; i < length; i++)
            {
                SilkMarshal.Free((nint)ptr[i]);
            }

            SilkMarshal.Free((nint)ptr);
        }
    }
}
