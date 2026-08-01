using Silk.NET.Core.Native;
using Silk.NET.Vulkan;

using System;

namespace TKingEngine.Infrastructure.Graphics.API.Vulkan.VkDiagnostics.VkValidation
{
    /// <summary>
    ///     🛠️ Utility class responsible for verifying that all required Vulkan validation layers defined by the engine are available on the current Vulkan runtime.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Provides verification helpers used during instance initialization
    ///         to ensure required validation layers are supported before enabling them.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="Vk"/>
    ///     </para>
    /// </remarks>
    internal static class VulkanValidationLayers
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // VALIDATE LAYER
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>✅ <i>Configured list of Vulkan validation layers required by the engine during instance creation.</i></summary>
        public static readonly string[] Enabled =
        [
            "VK_LAYER_KHRONOS_validation"
        ];

        // ════════════════════════════════════════════════════════════════════════════════
        // ARE SUPPORTED
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔍 Verifies whether every validation layer configured in <see cref="Enabled"/> is supported by the current Vulkan runtime.
        /// </summary>
        /// <remarks>
        ///     Queries system instance layers using <see cref="Vk.EnumerateInstanceLayerProperties(uint*, LayerProperties*)"/>
        ///     and performs string matching against required layer definitions.
        /// </remarks>
        /// <param name="api">🛠️ <i>The Vulkan API entry point used to query available instance layers.</i></param>
        /// <returns><see langword="true"/> if all required validation layers are present; otherwise, <see langword="false"/>.</returns>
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
                        string currentLayer = SilkMarshal.PtrToString((nint)availablePtr[j].LayerName)?? string.Empty;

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
