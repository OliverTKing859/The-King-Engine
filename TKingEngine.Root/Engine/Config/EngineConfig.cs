using TKingEngine.Infrastructure.Cursor.API.SilkNet.Settings;
using TKingEngine.Infrastructure.Input.API.SilkNet.Settings;
using TKingEngine.Infrastructure.Window.API.SilkNet.Settings;

using TKingEngine.Internal.Cursor.Settings;
using TKingEngine.Internal.Input.Backend.Config;
using TKingEngine.Internal.Input.Backend.Settings;
using TKingEngine.Internal.Window.Config;
using TKingEngine.Internal.Window.Settings;
using TKingEngine.Internal.Graphics.Config;
using TKingEngine.Internal.Graphics.Settings;

using TKingEngine.Graphics.API.SilkNet.Vulkan.Settings;
using TKingEngine.API.Module.Camera;
//using TKingEngine.Graphics.API.SilkNet.OpenGL.Settings;

namespace TKingEngine.Root.Engine.Config
{
    public sealed class EngineConfig
    {
        public CameraInputConfiguration CameraInput { get; init; } = new()
        {
            InvertX = false,
            InvertY = false
        };

        // ════════════════════════════════════════════════════════════════════════════════
        // GRAPHICS BACKEND / CONFIG
        // ════════════════════════════════════════════════════════════════════════════════
        public GraphicsSettings GraphicsSettings { get; init; } = new VulkanSettings();
        // public GraphicsSettings GraphicsSettings { get; init;  } = new OpenGLSettings();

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
