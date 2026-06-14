using TKingEngine.Abstractions.Engine.Infrastructure.Window.Settings;
using TKingEngine.Abstractions.Engine.Infrastructure.Window.Settings.OpenGL;
using TKingEngine.Abstractions.Engine.Infrastructure.Window.Settings.Vulkan;

namespace TKingEngine.Root.Engine.Config
{
    public static class EngineConfig
    {
        public static GraphicsBackendSettings Graphics { get; } = new VulkanSettings();

        // public static GraphicsBackendSettings Graphics { get; } = new OpenGLSettings();
    }
}
