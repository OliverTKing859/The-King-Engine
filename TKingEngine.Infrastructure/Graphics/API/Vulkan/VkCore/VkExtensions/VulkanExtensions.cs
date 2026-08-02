using Silk.NET.Core.Native;

using System;

namespace TKingEngine.Infrastructure.Graphics.API.Vulkan.VkCore.VkExtensions
{
    /// <summary>
    ///     🛠️ Utility class for converting managed Vulkan string arrays into unmanaged UTF-8 pointer arrays and releasing the allocated memory.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Handles conversion between managed string arrays and the unmanaged UTF-8 pointer arrays required by the Vulkan API.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="SilkMarshal"/>
    ///     </para>
    /// </remarks>
    internal static class VulkanExtensions
    {
        /// <summary>🗃️ Default Vulkan instance extensions required by the engine platform.</summary>
        public static readonly string[] InstanceExtensions =
        [
            "VK_KHR_surface",
            "VK_KHR_win32_surface",
            "VK_EXT_debug_utils"
        ];

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🗃️ Default Vulkan device extensions required by the engine.</summary>
        public static readonly string[] DeviceExtensions =
        [
            "VK_KHR_swapchain"
        ];

        // ════════════════════════════════════════════════════════════════════════════════
        // TO POINTER ARRAY
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     👋 Allocates an unmanaged pointer array from a managed string array, marshalling each string into a null-terminated UTF-8 byte pointer.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         Memory allocated by this method must be released using <see cref="FreePointerArray"/> to prevent unmanaged memory leaks.
        ///     </para>
        /// </remarks>
        /// <param name="extensions">🗃️ <i>The extension or layer names to marshal.</i></param>
        /// <returns>A pointer to an unmanaged array of UTF-8 string pointers.</returns>
        /// <exception cref="ArgumentNullException">💥 Thrown when <paramref name="extensions"/> is null.</exception>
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

        // ════════════════════════════════════════════════════════════════════════════════
        // FREE POINTER ARRAY
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧹 Releases all UTF-8 string pointers and the outer unmanaged pointer array previously created by <see cref="ToPointerArray"/>.
        ///     After this call the passed pointer becomes invalid and must no longer be accessed.
        /// </summary>
        /// <param name="ptr">🗃️ <i>The pointer array to release.</i></param>
        /// <param name="length">🔢 <i>The number of entries in the array.</i></param>
        public static unsafe void FreePointerArray(
            byte** ptr,
            int    length
            )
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
