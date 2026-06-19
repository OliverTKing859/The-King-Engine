using Silk.NET.Core.Native;

using System;

namespace TKingEngine.Infrastructure.Graphics.API.Vulkan.VkCoreModule.VkExtensionsSubModule
{
    /// <summary>
    ///     Provides utility methods for managing Vulkan extension and
    ///     validation layer name arrays.
    ///
    ///     Handles conversion between managed string arrays and the
    ///     unmanaged UTF-8 pointer arrays required by the Vulkan API.
    /// </summary>
    public static class VulkanExtensions
    {
        /// <summary>
        ///     Default Vulkan instance extensions required by the current
        ///     engine platform implementation.
        /// </summary>
        public static readonly string[] InstanceExtensions =
        [
            "VK_KHR_surface",
            "VK_KHR_win32_surface",
            "VK_EXT_debug_utils"
        ];

        public static readonly string[] DeviceExtensions =
        [
            "VK_KHR_swapchain"
        ];

        /// <summary>
        ///     Allocates an unmanaged pointer array from a managed string array,
        ///     marshalling each string into a null-terminated UTF-8 byte pointer.
        /// </summary>
        /// <param name="extensions">The extension or layer names to marshal.</param>
        /// <returns>
        ///     A pointer to an unmanaged array of UTF-8 string pointers.
        ///     Must be freed via <see cref="FreePointerArray"/> after use.
        /// </returns>
        /// <exception cref="ArgumentNullException">
        ///     Thrown when <paramref name="extensions"/> is null.
        /// </exception>
        public static unsafe byte** ToPointerArray(string[] extensions)
        {
            ArgumentNullException.ThrowIfNull(extensions);

            int    size = extensions.Length * sizeof(byte*);

            // ═══ Allocate unmanaged memory for the pointer array
            byte** ptr  = (byte**)SilkMarshal.Allocate(size);

            for (int i = 0; i < extensions.Length; i++)
            {
                // ═══ Convert each managed string into an unmanaged UTF-8 pointer
                ptr[i] = (byte*)SilkMarshal.StringToPtr(extensions[i]);
            }

            return ptr;
        }

        /// <summary>
        ///     Frees all individual string pointers and the outer pointer array
        ///     previously allocated by <see cref="ToPointerArray"/>.
        /// </summary>
        /// <param name="ptr">The pointer array to release.</param>
        /// <param name="length">The number of entries in the array.</param>
        public static unsafe void FreePointerArray(byte** ptr, int length)
        {
            for (int i = 0; i < length; i++)
            {
                // ═══ Release the unmanaged UTF-8 string
                SilkMarshal.Free((nint)ptr[i]);
            }

            // ═══ Release the outer pointer array
            SilkMarshal.Free((nint)ptr);
        }
    }
}
