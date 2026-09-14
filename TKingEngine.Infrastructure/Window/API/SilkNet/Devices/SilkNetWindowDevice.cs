using Silk.NET.Input;
using Silk.NET.Windowing;

using System;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.Graphics.API.SilkNet.OpenGL.Settings;
using TKingEngine.Graphics.API.SilkNet.Vulkan.Settings;
using TKingEngine.Infrastructure.Window.API.SilkNet.Helpers;
using TKingEngine.Infrastructure.Window.API.SilkNet.InputContext;
using TKingEngine.Infrastructure.Window.API.SilkNet.NativeHandle;
using TKingEngine.Internal.Graphics.Config;
using TKingEngine.Internal.Graphics.Settings;
using TKingEngine.Internal.Window;
using TKingEngine.Internal.Window.Config;
using TKingEngine.Internal.Window.Context.Handle;
using TKingEngine.Internal.Window.Context.InputContext;

using TKingEngine.Mathematics.Albredo.Vector2;

using EngineWindow = TKingEngine.API.Module.Window.IWindow;

using SilkNetWindow = Silk.NET.Windowing.IWindow;

namespace TKingEngine.Infrastructure.Window.API.SilkNet.Devices
{
    /// <summary>
    ///     🪟 Provides the concrete window device implementation using Silk.NET as the
    ///     underlying windowing backend.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <see cref="SilkNetWindowDevice"/> creates and controls the native Silk.NET
    ///         window while exposing its functionality through the engine window abstractions.
    ///     </para>
    ///     <para>
    ///         It also provides access to the native window handle and creates the
    ///         window-associated input context during the window load phase.
    ///     </para>
    ///     <para>
    ///         ⛔ Window creation, execution, centering, and rendering operations are intended
    ///         to be performed on the main execution thread.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="EngineWindow"/>
    ///         <seealso cref="IWindowContext"/>
    ///         <seealso cref="SilkNetNativeWindowHandle"/>
    ///         <seealso cref="SilkNetWindowInputContext"/>
    ///     </para>
    /// </remarks>
    internal sealed class SilkNetWindowDevice : EngineWindow, IWindowContext
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Provides the logging service used by the window device.</i></summary>
        private readonly        ILogger     logger;
        /// <summary>📦 <i>Defines the log category used for window infrastructure operations.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Window;
        /// <summary>🧭 <i>Defines the log context identifying Silk.NET window operations.</i></summary>
        private static readonly string      LogContext  = "SilkNET";

        /// <summary>🛠️ <i>Stores the underlying Silk.NET window instance.</i></summary>
        private readonly SilkNetWindow        window;
        private bool                          isFocused = true;

        /// <summary>🎮 <i>Stores the input context associated with the native window.</i></summary>
        private          IWindowInputContext? inputContext;

        // ════════════════════════════════════════════════════════════════════════════════
        // EVENTS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public event Action?             Loaded;
        /// <inheritdoc />
        public event Action<double>?     Updated;
        /// <inheritdoc />
        public event Action<double>?     Rendered;
        /// <inheritdoc />
        public event Action?             OnClose;
        /// <inheritdoc />
        public event Action<Vec2I<int>>? OnResize;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public Vec2I<int> Size   => window.Size.ToAbstraction();
        /// <inheritdoc />
        public bool       IsOpen => !window.IsClosing;
        public bool       IsFocused => isFocused;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════

        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="SilkNetWindowDevice"/> class.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         Configures the Silk.NET window according to the supplied window,
        ///         renderer, and graphics settings.
        ///     </para>
        ///     <para>
        ///         The selected graphics settings determine the graphics API configuration
        ///         used when creating the native window.
        ///     </para>
        ///     <para>
        ///         Silk.NET lifecycle callbacks are registered during initialization and
        ///         forwarded through the corresponding engine window events.
        ///     </para>
        /// </remarks>
        /// <param name="windowConfig">
        ///     📦 Window configuration containing the window title, dimensions,
        ///     fullscreen state, and border configuration.
        /// </param>
        /// <param name="rendererConfig">⚙️ Renderer configuration containing the VSync setting.</param>
        /// <param name="graphicsSettings">🛠️ Graphics settings defining the graphics API and its version configuration.</param>
        /// <param name="logger">🖨️ Logging service used for window infrastructure diagnostics.</param>
        /// <exception cref="ArgumentException">
        ///     Thrown when the supplied graphics settings type is not supported.
        /// </exception>
        public SilkNetWindowDevice(
            WindowConfig     windowConfig,
            GraphicsConfig   rendererConfig,
            GraphicsSettings graphicsSettings,
            ILogger          logger
            )
        {
            ArgumentNullException.ThrowIfNull(windowConfig);
            ArgumentNullException.ThrowIfNull(rendererConfig);
            ArgumentNullException.ThrowIfNull(graphicsSettings);
            ArgumentNullException.ThrowIfNull(logger);

            this.logger       = logger;

            GraphicsAPI api;

            switch (graphicsSettings)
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

                throw new ArgumentException(
                    $"{LogCategory}:{LogContext} Unsupported graphics backend settings type '{graphicsSettings.GetType().Name}'."
                );
            }

            var options = WindowOptions.Default with
            {
                Title        = windowConfig.Title,
                Size         = new Vec2I<int>(windowConfig.Width, windowConfig.Height).ToSilk(),
                VSync        = rendererConfig.VSync,
                WindowState  = windowConfig.Fullscreen ? WindowState.Fullscreen : WindowState.Normal,
                WindowBorder = windowConfig.Borderless ? WindowBorder.Hidden : WindowBorder.Resizable,
                API          = api
            };

            window = Silk.NET.Windowing.Window.Create(options);

            // ═══ 🔄 Forward Silk.NET lifecycle events to engine events
            window.Load    += OnWindowLoad;
            window.Update  += deltaTime => Updated?.Invoke(deltaTime);
            window.Render  += deltaTime => Rendered?.Invoke(deltaTime);
            window.Closing += () =>        OnClose?.Invoke();
            window.Resize  += size =>      OnResize?.Invoke(size.ToAbstraction());
            window.FocusChanged += focused => isFocused = focused;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // ON WINDOW LOAD
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🟢 Initializes the input context after the native Silk.NET window has completed
        ///     its loading phase and then raises the engine <see cref="Loaded"/> event.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         The Silk.NET input context is created from the native window during the
        ///         window load callback.
        ///     </para>
        ///     <para>
        ///         The engine <see cref="Loaded"/> event is raised only after the input context
        ///         has been created, allowing consumers to access <see cref="GetInput"/>
        ///         during subsequent initialization.
        ///     </para>
        /// </remarks>
        private void OnWindowLoad()
        {
            inputContext = new SilkNetWindowInputContext(window.CreateInput());

            Loaded?.Invoke();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // PUBLIC API
        // ════════════════════════════════════════════════════════════════════════════════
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

            var size   = window.Size;
            var bounds = monitor.Bounds.Size;

            var centered = new Vec2I<int>(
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

        // ════════════════════════════════════════════════════════════════════════════════
        // NATIVE HANDLE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public INativeWindowHandle GetNativeHandle()
        {
            if (window.Native is not { } native)
                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} Cannot retrieve native handle before the window is initialized. " +
                    "Call GetNativeHandle() only after the window.Load event has fired."
                );

            return new SilkNetNativeWindowHandle(native);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // INPUT CONTEXT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public IWindowInputContext GetInput()
        {
            if (inputContext is null)
                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} Cannot retrieve input context before the window is initialised. " +
                    "Call GetInput() only after the window.Load event has fired."
                );

            return inputContext;
        }
    }
}
