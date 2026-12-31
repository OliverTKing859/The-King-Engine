using System.Runtime.InteropServices;

using TKingEngine.Mathematics.Albredo;

namespace TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkRender.VkRenderer
{
    /// <summary>
    ///     Sequential push-constant block carrying the transform matrices and viewport
    ///     size for the renderer's draw passes.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct VulkanTransformPushConstants
    {
        public  Mat4x4 Model;
        public  Mat4x4 View;
        public  Mat4x4 Projection;
        public  float  ViewportWidth;
        public  float  ViewportHeight;
        private float  Padding0;
        private float  Padding1;

        public VulkanTransformPushConstants(
            Mat4x4 model,
            Mat4x4 view,
            Mat4x4 projection,
            float  viewportWidth,
            float  viewportHeight
            )
        {
            Model          = model;
            View           = view;
            Projection     = projection;
            ViewportWidth  = viewportWidth;
            ViewportHeight = viewportHeight;
            Padding0       = 0f;
            Padding1       = 0f;
        }
    }
}