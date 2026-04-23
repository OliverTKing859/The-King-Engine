using Silk.NET.Input;
using Silk.NET.Windowing;

using System;
using TKingEngine.Abstractions.Engine.Core.EngineDebug;
using TKingEngine.Abstractions.Engine.Core.Window;
using TKingEngine.Abstractions.Engine.Math;
using TKingEngine.Infrastructure.Helpers;

using EngineWindow = TKingEngine.Abstractions.Engine.Core.Window.IWindow;
using SilkWindow = Silk.NET.Windowing.IWindow;


namespace TKingEngine.Infrastructure.Windowing.SilkNet
{
    public class SilkNetWindow : EngineWindow
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        private readonly SilkWindow window;

        private readonly ILogger logger;

        // ════════════════════════════════════════════════════════════
        // INPUT CONTEXT
        // ════════════════════════════════════════════════════════════
        public IInputContext CreateInput() => window.CreateInput();
        // ════════════════════════════════════════════════════════════
        // EVENTS
        // ════════════════════════════════════════════════════════════
        public event Action? Loaded;
        public event Action<double>? Updated;
        public event Action<double>? Rendered;
        public event Action? OnClose;
        public event Action<Vec2D<int>>? OnResize;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        public SilkNetWindow(
            WindowSettings windowSettings,
            OpenGLSettings glSettings,
            ILogger logger
            )
        {
            this.logger = logger;

            var options = WindowOptions.Default with
            {
                Title = windowSettings.Title,
                Size = new Vec2D<int>(windowSettings.Width, windowSettings.Height).ToSilk(),
                VSync = windowSettings.VSync,
                WindowState = windowSettings.Fullscreen ? WindowState.Fullscreen : WindowState.Normal,
                API = new GraphicsAPI(
                    ContextAPI.OpenGL,
                    ContextProfile.Core,
                    glSettings.DebugContext 
                        ? ContextFlags.Debug | ContextFlags.ForwardCompatible 
                        : ContextFlags.ForwardCompatible,
                    new APIVersion(glSettings.GLMajorVersion, glSettings.GLMinorVersion)
                )
            };

            window = Window.Create(options);

            window.Load += () => Loaded?.Invoke();
            window.Update += deltaTime => Updated?.Invoke(deltaTime);
            window.Render += deltaTime => Rendered?.Invoke(deltaTime);
            window.Closing += () => OnClose?.Invoke();
            window.Resize += size => OnResize?.Invoke(size.ToAbstraction());

            logger.Info($"[WINDOW] Window created ({windowSettings.Width}x{windowSettings.Height}, OpenGL {glSettings.GLMajorVersion}.{glSettings.GLMinorVersion})");
        }

        // ════════════════════════════════════════════════════════════
        // FIELDS METHODS
        // ════════════════════════════════════════════════════════════
        public void Run() => window.Run();
        public void Close() => window.Close();

        public void Center()
        {
            if (window.Monitor is not { } monitor)
                return;

            var size = window.Size;
            var bounds = monitor.Bounds.Size;

            var centered = new Vec2D<int>(
                (bounds.X - size.X) / 2,
                (bounds.Y - size.Y) / 2
                );

            window.Position = centered.ToSilk();
        }

        public Vec2D<int> Size => window.Size.ToAbstraction();

        public bool IsOpen => !window.IsClosing;
    }
}