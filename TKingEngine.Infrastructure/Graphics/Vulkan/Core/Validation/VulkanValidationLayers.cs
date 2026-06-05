using Silk.NET.Core.Native;
using Silk.NET.Vulkan;

namespace TKingEngine.Infrastructure.Graphics.Vulkan.Core.Validation
{
    /// <summary>
    /// Stellt Vulkan-Validierungsebenen (Validation Layers) bereit und bietet
    /// Methoden zur Überprüfung deren Verfügbarkeit auf dem aktuellen System.
    /// </summary>
    public static class VulkanValidationLayers
    {
        /// <summary>
        /// Enthält die Namen der aktivierten Vulkan-Validierungsebenen.
        /// </summary>
        public static readonly string[] Enabled =
        [
            "VK_LAYER_KHRONOS_validation"
        ];

        /// <summary>
        /// Überprüft, ob alle in <see cref="Enabled"/> definierten Validierungsebenen
        /// vom aktuellen System unterstützt werden.
        /// </summary>
        /// <param name="api">Die Vulkan-API-Instanz, über die die verfügbaren Ebenen abgefragt werden.</param>
        /// <returns>
        /// <see langword="true"/>, wenn alle erforderlichen Validierungsebenen unterstützt werden;
        /// andernfalls <see langword="false"/>.
        /// </returns>
        public static unsafe bool AreSupported(Vk api)
        {
            uint layerCount = 0;
            api.EnumerateInstanceLayerProperties(&layerCount, null);

            LayerProperties[] availableLayers = new LayerProperties[layerCount];

            fixed (LayerProperties* availablePtr = availableLayers)
            {
                api.EnumerateInstanceLayerProperties(&layerCount, availablePtr);

                for (int i = 0; i < Enabled.Length; i++)
                {
                    string requiredLayer = Enabled[i];

                    bool found = false;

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

                    if (!found)
                        return false;
                }
            }

            return true;
        }
    }
}
