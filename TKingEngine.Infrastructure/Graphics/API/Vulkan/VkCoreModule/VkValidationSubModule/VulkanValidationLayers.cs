using Silk.NET.Core.Native;
using Silk.NET.Vulkan;

using System;

namespace TKingEngine.Infrastructure.Graphics.API.Vulkan.VkCoreModule.VkValidationSubModule
{
    /// <summary>
    ///     Provides access to Vulkan validation layers and utility methods
    ///     for verifying their availability on the current system.
    /// </summary>
    public static class VulkanValidationLayers
    {
        /// <summary>
        ///     Provides Vulkan validation layer definitions and helper methods
        ///     for verifying validation layer support during instance creation.
        /// </summary>
        public static readonly string[] Enabled =
        [
            "VK_LAYER_KHRONOS_validation"
        ];

        /// <summary>
        ///     Determines whether all validation layers listed in
        ///     <see cref="Enabled"/> are supported by the Vulkan runtime.
        /// </summary>
        /// <param name="api">
        ///     The Vulkan API instance used to query available validation layers.
        /// </param>
        /// <returns>
        ///     <see langword="true"/> if all required validation layers are available;
        ///     otherwise <see langword="false"/>.
        /// </returns>
        public static unsafe bool AreSupported(Vk api)
        {
            ArgumentNullException.ThrowIfNull(api);

            // ═══ Query the number of available Vulkan validation layers
            uint layerCount = 0;

            api.EnumerateInstanceLayerProperties(&layerCount, null);

            // ═══ Allocate managed storage for all reported layer properties
            LayerProperties[] availableLayers = new LayerProperties[layerCount];

            fixed (LayerProperties* availablePtr = availableLayers)
            {
                // ═══ Retrieve detailed information for each available layer
                api.EnumerateInstanceLayerProperties(&layerCount, availablePtr);

                // ═══ Verify that every required validation layer is available
                for (int i = 0; i < Enabled.Length; i++)
                {
                    string requiredLayer = Enabled[i];

                    bool found = false;

                    // ═══ Search the current required layer in the available layer list
                    for (int j = 0; j < layerCount; j++)
                    {
                        string currentLayer =
                            SilkMarshal.PtrToString((nint)availablePtr[j].LayerName)
                            ?? string.Empty;

                        if (currentLayer == requiredLayer)
                        {
                            found = true;
                            break;
                        }
                    }
                    // ═══ A required validation layer is missing
                    if (!found)
                    {
                        return false;
                    }
                }
            }

            return true;
        }
    }
}
