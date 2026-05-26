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
            uint count = 0;
            api.EnumerateInstanceLayerProperties(&count, null);

            LayerProperties* layers = stackalloc LayerProperties[(int)count];
            api.EnumerateInstanceLayerProperties(&count, layers);

            for (int i = 0; i < Enabled.Length; i++)
            {
                string required = Enabled[i];

                bool found = false;

                for (int j = 0; j < count; j++)
                {
                    string layerName = SilkMarshal.PtrToString((int)layers[j].LayerName) ?? string.Empty;

                    if (layerName == required)
                    {
                        found = true;
                        break;
                    }
                }

                if (!found)
                    return false;
            }

            return true;
        }
    }
}
