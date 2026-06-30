using Silk.NET.Input;
using Silk.NET.Windowing;

using System;

using TKingEngine.Abstractions.Core.Math;
using TKingEngine.Abstractions.Infrastructure.Graphics.API.OpenGL.Settings;
using TKingEngine.Abstractions.Infrastructure.Graphics.API.Vulkan.Settings;
using TKingEngine.Abstractions.Infrastructure.Graphics.Backend.Settings;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Window.Handle;
using TKingEngine.Abstractions.Module.Window.Input;
using TKingEngine.Abstractions.Module.Window.Settings;

using TKingEngine.Infrastructure.Helpers;

using EngineWindow = TKingEngine.Abstractions.Module.Window.IWindow;
using SilkWindow   = Silk.NET.Windowing.IWindow;


namespace TKingEngine.Infrastructure.Windowing.SilkNet
{
    /// <summary>
    ///     ⚙️ Silk.NET implementation of the engine window abstraction.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Responsible for translating engine window settings
    ///         into Silk.NET runtime configuration.
    ///     </para>
    ///
    ///     <para>
    ///         Provides lifecycle event forwarding, native window
    ///         handle access, input context creation, and render loop
    ///         integration.
    ///     </para>
    /// </remarks>
    public class SilkNetWindow
        : EngineWindow
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ 🧠 Console Logger
        private readonly        ILogger     logger;
        // ═══ 📦 Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Window;
        // ═══ 🧭 Logging Context
        private static readonly string      LogContext  = "SilkNET";

        // ═══ ⚙️ Native Silk.NET window
        private readonly SilkWindow window;

        // ════════════════════════════════════════════════════════════
        // EVENTS
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public event Action?             Loaded;

        /// <inheritdoc />
        public event Action<double>?     Updated;

        /// <inheritdoc />
        public event Action<double>?     Rendered;

        /// <inheritdoc />
        public event Action?             OnClose;

        /// <inheritdoc />
        public event Action<Vec2D<int>>? OnResize;

        // ════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     📦 Gets the current window size.
        /// </summary>
        public Vec2D<int> Size   => window.Size.ToAbstraction();

        /// <summary>
        ///     📦 Gets a value indicating whether the window is open.
        /// </summary>
        public bool       IsOpen => !window.IsClosing;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     ⚙️ Initializes a new Silk.NET window instance and
        ///     configures the graphics backend integration.
        /// </summary>
        /// <param name="windowSettings">The settings for the window.</param>
        /// <param name="glSettings">The OpenGL settings for the window.</param>
        /// <param name="logger">The <see cref="ILogger"/> instance for logging.</param>
        public SilkNetWindow(
            WindowSettings          windowSettings,
            GraphicsBackendSettings backendSettings,
            ILogger                 logger
            )
        {
            this.logger = logger;

            GraphicsAPI api;

            switch (backendSettings)
            {
                case OpenGLSettings gl:
                    api = new GraphicsAPI(
                        ContextAPI.OpenGL,
                        ContextProfile.Core,
                        gl.DebugContext
                            ? ContextFlags.Debug | ContextFlags.ForwardCompatible
                            : ContextFlags.ForwardCompatible,

                        new APIVersion(
                            gl.GLMajorVersion,
                            gl.GLMinorVersion
                        )
                    );
                    break;

                case VulkanSettings vk:
                    api = new GraphicsAPI(
                        ContextAPI.Vulkan,
                        new APIVersion(
                            vk.VulkanMajorVersion,
                            vk.VulkanMinorVersion
                        )
                    );
                    break;

                default:

                logger.Error(
                    LogCategory,
                    LogContext,
                    $"Unsupported graphics backend settings type '{backendSettings.GetType().Name}'."
                );

                throw new ArgumentException(
                    $"{LogCategory}:{LogContext} Unsupported graphics backend settings type '{backendSettings.GetType().Name}'."
                );
            }

            var options = WindowOptions.Default with
            {
                Title       = windowSettings.Title,
                Size        = new Vec2D<int>(windowSettings.Width, windowSettings.Height).ToSilk(),
                VSync       = windowSettings.VSync,
                WindowState = windowSettings.Fullscreen ? WindowState.Fullscreen : WindowState.Normal,
                API         = api
            };

            window = Window.Create(options);

            // ═══ 🔄 Forward Silk.NET lifecycle events to engine events
            window.Load    += () =>        Loaded?.Invoke();
            window.Update  += deltaTime => Updated?.Invoke(deltaTime);
            window.Render  += deltaTime => Rendered?.Invoke(deltaTime);
            window.Closing += () =>        OnClose?.Invoke();
            window.Resize  += size =>      OnResize?.Invoke(size.ToAbstraction());
        }

        // ════════════════════════════════════════════════════════════
        // PUBLIC API
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Run()
            => window.Run();

        /// <inheritdoc />
        public void Close()
            => window.Close();

        /// <inheritdoc />
        public void Center()
        {
            if (window.Monitor is not { } monitor)
            {
                logger.Warn(
                    LogCategory,
                    LogContext,
                    "Cannot center window - no monitor found"
                );

                return;
            }

            var size = window.Size;
            var bounds = monitor.Bounds.Size;

            var centered = new Vec2D<int>(
                (bounds.X - size.X) / 2,
                (bounds.Y - size.Y) / 2
                );

            window.Position = centered.ToSilk();

            logger.Debug(
                LogCategory,
                LogContext,
                "Window centered"
            );
        }

        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     ⚙️ Creates a backend-specific input context
        ///     for this window instance.
        /// </summary>
        /// <returns>The <see cref="IInputContext"/> for the window.</returns>
        public IWindowInputContext CreateInput()
            => new SilkNetWindowInputContext(window.CreateInput());

        // ════════════════════════════════════════════════════════════
        // NATIVE HANDLE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     📦 Returns the platform-specific native window handle
        ///     as a backend-agnostic abstraction.
        /// </summary>
        /// <remarks>
        ///     Must be called <b>after</b> the Silk.NET window has been initialised
        ///     (i.e. inside or after the <c>window.Load</c> event), because
        ///     <c>window.Native</c> is <see langword="null"/> before that point.
        ///     In the engine lifecycle this is satisfied because <c>WindowModule.Wire()</c>
        ///     is called before the render loop starts and the factory is invoked inside
        ///     <c>RendererModule.Wire()</c>, which runs after the window is loaded.
        /// </remarks>
        /// <returns>
        ///     An <see cref="INativeWindowHandle"/> wrapping the Silk.NET native window handles.
        /// </returns>
        /// <exception cref="InvalidOperationException">
        ///     Thrown when <c>window.Native</c> is <see langword="null"/>,
        ///     indicating the window has not been initialised yet.
        /// </exception>
        public INativeWindowHandle GetNativeHandle()
        {
            if (window.Native is not { } native)
            {
                logger.Error(
                    LogCategory,
                    LogContext,
                    "Cannot retrieve native handle before the window is initialised." +
                    "Call GetNativeHandle() only after the window.Load event has fired."
                );

                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} Cannot retrieve native handle before the window is initialised." +
                    "Call GetNativeHandle() only after the window.Load event has fired."
                );
            }

            return new SilkNetNativeWindowHandle(
                native
            );
        }
    }
}
