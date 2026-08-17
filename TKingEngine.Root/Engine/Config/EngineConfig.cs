//using TKingEngine.Infrastructure.Graphics.API.OpenGL.Settings;

using TKingEngine.Infrastructure.Cursor.API.SilkNet.Settings;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.Settings;
using TKingEngine.Infrastructure.Input.API.SilkNet.Settings;
using TKingEngine.Infrastructure.Window.API.SilkNet.Settings;

using TKingEngine.Internal.Cursor.Settings;
using TKingEngine.Internal.Graphics.Config;
using TKingEngine.Internal.Graphics.Settings;
using TKingEngine.Internal.Input.Backend.Config;
using TKingEngine.Internal.Input.Backend.Settings;
using TKingEngine.Internal.Window.Config;
using TKingEngine.Internal.Window.Settings;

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
