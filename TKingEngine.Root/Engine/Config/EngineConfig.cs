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

using TKingEngine.Internal.Input.Backend.Config;
using TKingEngine.Internal.Input.Backend.Settings;

namespace TKingEngine.Root.Engine.Config
{
    public static class EngineConfig
    {

        // ════════════════════════════════════════════════════════════════════════════════
        // GRAPHICS BACKEND / CONFIG
        // ════════════════════════════════════════════════════════════════════════════════
        public static GraphicsSettings GraphicsSettings { get; } = new VulkanSettings();

        //public static GraphicsBackendSettings Graphics { get; } = new OpenGLSettings();

        public static GraphicsConfig GraphicsConfig { get; } = new GraphicsConfig
        {
            VSync = true
        };

        // ════════════════════════════════════════════════════════════════════════════════
        // WINDOW BACKEND / CONFIG
        // ════════════════════════════════════════════════════════════════════════════════
        public static WindowSettings WindowSettings { get; } = new SilkNetWindowSettings();

        public static WindowConfig WindowConfig { get; } = new WindowConfig
        {
            Title       = "TKing Engine",
            Width       = 1280,
            Height      = 720,
            Resizable   = true,
            Fullscreen  = false,
            Borderless  = false
        };

        // ════════════════════════════════════════════════════════════════════════════════
        // CURSOR BACKEND
        // ════════════════════════════════════════════════════════════════════════════════
        public static CursorSettings CursorSettings { get; } = new SilkNetCursorSettings();

        // ════════════════════════════════════════════════════════════════════════════════
        // INPUT BACKEND
        // ════════════════════════════════════════════════════════════════════════════════
        public static InputSettings  InputSettings  { get; } = new SilkNetInputSettings();

        public static InputConfig InputConfig { get; } = new InputConfig
        {
            EnableKeyboard = true,
            EnableMouse    = true,
            EnableGamepad  = false
        };
    }
}
