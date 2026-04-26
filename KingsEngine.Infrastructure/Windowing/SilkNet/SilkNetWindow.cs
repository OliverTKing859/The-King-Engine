using Silk.NET.Input;
using Silk.NET.Windowing;

using System;
using TKingEngine.Abstractions.Core.Engine.Logger;
using TKingEngine.Abstractions.Core.Engine.Math;
using TKingEngine.Abstractions.Core.Engine.Window;
using TKingEngine.Infrastructure.Helpers;

using EngineWindow = TKingEngine.Abstractions.Core.Engine.Window.IWindow;
using SilkWindow = Silk.NET.Windowing.IWindow;


namespace TKingEngine.Infrastructure.Windowing.SilkNet
{
    /// <summary>
    /// Silk.NET implementation of the engine window abstraction.
    /// Handles lifecycle, rendering loop and input context bridging.
    /// </summary>
    /// <remarks>
    /// Infrastructure layer implementation for <see cref="TKingEngine.Abstractions.Core.Engine.Window.IWindow"/>.
    /// Responsible for translating engine window settings into Silk.NET runtime configuration.
    /// </remarks>
    public class SilkNetWindow : EngineWindow
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        private readonly SilkWindow window;

        private readonly ILogger logger;

        // ════════════════════════════════════════════════════════════
        // EVENTS
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public event Action? Loaded;

        /// <inheritdoc />
        public event Action<double>? Updated;

        /// <inheritdoc />
        public event Action<double>? Rendered;

        /// <inheritdoc />
        public event Action? OnClose;

        /// <inheritdoc />
        public event Action<Vec2D<int>>? OnResize;

        // ════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public Vec2D<int> Size => window.Size.ToAbstraction();

        /// <inheritdoc />
        public bool IsOpen => !window.IsClosing;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Initializes a new instance of the <see cref="SilkNetWindow"/> class.
        /// </summary>
        /// <param name="windowSettings">The settings for the window.</param>
        /// <param name="glSettings">The OpenGL settings for the window.</param>
        /// <param name="logger">The <see cref="ILogger"/> instance for logging.</param>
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

            // ═══ Lifecycle bindings
            window.Load += () => Loaded?.Invoke();
            window.Update += deltaTime => Updated?.Invoke(deltaTime);
            window.Render += deltaTime => Rendered?.Invoke(deltaTime);
            window.Closing += () => OnClose?.Invoke();
            window.Resize += size => OnResize?.Invoke(size.ToAbstraction());

            logger.Info($"[SYSTEM] WINDOW initialized successfully");
        }

        // ════════════════════════════════════════════════════════════
        // PUBLIC API
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Run() => window.Run();

        /// <inheritdoc />
        public void Close() => window.Close();

        /// <inheritdoc />
        public void Center()
        {
            if (window.Monitor is not { } monitor)
            {
                logger.Warn("[WINDOW] Cannot center window - no monitor found");
                return;
            }

            var size = window.Size;
            var bounds = monitor.Bounds.Size;

            var centered = new Vec2D<int>(
                (bounds.X - size.X) / 2,
                (bounds.Y - size.Y) / 2
                );

            window.Position = centered.ToSilk();

            logger.Debug("[WINDOW] Window centered");
        }

        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Creates an input context for the window.
        /// </summary>
        /// <returns>The <see cref="IInputContext"/> for the window.</returns>
        public IInputContext CreateInput() => window.CreateInput();
    }
}
