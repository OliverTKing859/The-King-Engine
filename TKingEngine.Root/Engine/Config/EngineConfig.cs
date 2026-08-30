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
    public sealed class EngineConfig
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // GRAPHICS BACKEND / CONFIG
        // ════════════════════════════════════════════════════════════════════════════════
        public GraphicsSettings GraphicsSettings { get; init; } = new VulkanSettings();
        //public static GraphicsBackendSettings Graphics { get; init;  } = new OpenGLSettings();

        public GraphicsConfig   GraphicsConfig   { get; init; } = new GraphicsConfig
        {
            VSync = true
        };

        // ════════════════════════════════════════════════════════════════════════════════
        // WINDOW BACKEND / CONFIG
        // ════════════════════════════════════════════════════════════════════════════════
        public WindowSettings WindowSettings { get; init; } = new SilkNetWindowSettings();
        public WindowConfig   WindowConfig   { get; init; } = new WindowConfig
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
        public CursorSettings CursorSettings { get; init; } = new SilkNetCursorSettings();

        // ════════════════════════════════════════════════════════════════════════════════
        // INPUT BACKEND
        // ════════════════════════════════════════════════════════════════════════════════
        public InputSettings  InputSettings { get; init; } = new SilkNetInputSettings();
        public InputConfig    InputConfig   { get; init; } = new InputConfig
        {
            EnableKeyboard = true,
            EnableMouse    = true,
            EnableGamepad  = false
        };
    }
}
