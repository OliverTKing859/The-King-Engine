using Silk.NET.Core.Native;

namespace TKingEngine.Infrastructure.Graphics.Vulkan.Core.Extensions
{
    /// <summary>
    /// Provides static helpers for managing Vulkan extension and validation layer name arrays.
    /// Handles marshalling of managed string arrays into unmanaged pointer arrays
    /// required by the Vulkan API.
    /// </summary>
    public static class VulkanExtensions
    {
        /// <summary>
        /// The set of required Vulkan instance extensions.
        /// Includes surface support, Win32 surface integration, and the debug utilities extension.
        /// </summary>
        public static readonly string[] InstanceExtensions =
        [
            "VK_KHR_surface",
            "VK_KHR_win32_surface",
            "VK_EXT_debug_utils"
        ];

        /// <summary>
        /// Allocates an unmanaged pointer array from a managed string array,
        /// marshalling each string into a null-terminated UTF-8 byte pointer.
        /// </summary>
        /// <param name="extensions">The extension or layer names to marshal.</param>
        /// <returns>
        /// A pointer to an unmanaged array of UTF-8 string pointers.
        /// Must be freed via <see cref="FreePointerArray"/> after use.
        /// </returns>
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

        /// <summary>
        /// Frees all individual string pointers and the outer pointer array
        /// previously allocated by <see cref="ToPointerArray"/>.
        /// </summary>
        /// <param name="ptr">The pointer array to release.</param>
        /// <param name="length">The number of entries in the array.</param>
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
