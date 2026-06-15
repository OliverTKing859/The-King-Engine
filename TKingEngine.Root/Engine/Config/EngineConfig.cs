//using TKingEngine.Abstractions.Engine.Infrastructure.Graphics.API.OpenGL.Settings;
using TKingEngine.Abstractions.Engine.Infrastructure.Graphics.API.Vulkan.Settings;
using TKingEngine.Abstractions.Engine.Infrastructure.Graphics.Backend.Settings;

namespace TKingEngine.Root.Engine.Config
{
    public static class EngineConfig
    {
        public static GraphicsBackendSettings Graphics { get; } = new VulkanSettings();

        //public static GraphicsBackendSettings Graphics { get; } = new OpenGLSettings();
    }
}
