using Silk.NET.Core.Native;
using Silk.NET.Vulkan;

namespace TKingEngine.Infrastructure.Graphics.Vulkan.VKValidation
{
    public static class ValidationLayers
    {
        public static readonly string[] Enabled =
        [
            "VK_LAYER_KHRONOS_validation"
        ];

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
