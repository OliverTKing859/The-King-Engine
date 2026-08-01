//using TKingEngine.Abstractions.Engine.Infrastructure.Graphics.API.OpenGL.Settings;
using TKingEngine.Abstractions.Infrastructure.Cursor.API.SilkNet.Settings;
using TKingEngine.Abstractions.Infrastructure.Cursor.Backend.Settings;
using TKingEngine.Abstractions.Infrastructure.Graphics.API.Vulkan.Settings;
using TKingEngine.Abstractions.Infrastructure.Graphics.Backend.Config;
using TKingEngine.Abstractions.Infrastructure.Graphics.Backend.Settings;
using TKingEngine.Abstractions.Infrastructure.Input.API.SilkNet.Settings;
using TKingEngine.Abstractions.Infrastructure.Windowing.API.SilkNet.Settings;
using TKingEngine.Abstractions.Infrastructure.Windowing.Backend.Config;
using TKingEngine.Abstractions.Infrastructure.Windowing.Backend.Settings;

namespace TKingEngine.Root.Engine.Config
{
    public static class EngineConfig
    {

        // ════════════════════════════════════════════════════════════
        // GRAPHICS
        // ════════════════════════════════════════════════════════════
        public static GraphicsBackendSettings Graphics { get; } = new VulkanSettings();

        //public static GraphicsBackendSettings Graphics { get; } = new OpenGLSettings();

        // ════════════════════════════════════════════════════════════
        // RENDERER
        // ════════════════════════════════════════════════════════════
        public static RendererConfig Renderer { get; } = new RendererConfig
        {
            VSync = true
        };

        // ════════════════════════════════════════════════════════════
        // WINDOW BACKEND
        // ════════════════════════════════════════════════════════════
        public static WindowBackendSettings WindowBackend { get; } = new SilkNetWindowSettings();

        // ════════════════════════════════════════════════════════════
        // WINDOW CONFIG
        // ════════════════════════════════════════════════════════════
        public static WindowConfig Window { get; } = new WindowConfig
        {
            Title       = "TKing Engine",
            Width       = 1280,
            Height      = 720,
            Fullscreen  = false,
            Resizable   = true,
            Borderless  = false
        };

        // ════════════════════════════════════════════════════════════
        // CURSOR BACKEND
        // ════════════════════════════════════════════════════════════
        public static CursorBackendSettings CursorBackend { get; } = new SilkNetCursorSettings();

        // ════════════════════════════════════════════════════════════
        // INPUT
        // ════════════════════════════════════════════════════════════
        // public static CursorBackendSettings InputBackend { get; } = new SilkNetInputSettings();
    }
}
