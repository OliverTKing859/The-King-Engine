using Silk.NET.Input;
using Silk.NET.Windowing;

using System;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Window;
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
using EngineWindowState = TKingEngine.API.Module.Window.WindowState;

using SilkNetWindow = Silk.NET.Windowing.IWindow;
using TKingEngine.Internal.Window.Settings;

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
    internal sealed class SilkNetWindowDevice : EngineWindow, IWindowContext, IWindowSettingsApplier, IDisposable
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
        private bool                          hasPendingResize;
        private EngineWindowState             state = EngineWindowState.Created;
        private Vec2I<int>                    clientExtent;
        private Vec2I<int>                    framebufferExtent;
        private Vec2I<int>                    lastWindowedSize;
        private Vec2I<int>                    lastWindowedPosition;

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
        public WindowId Id { get; }
        public Vec2I<int> ClientExtent => clientExtent;
        public Vec2I<int> FramebufferExtent => framebufferExtent;
        public Vec2I<int> Size => ClientExtent;

        public void Apply(WindowSettings settings)
        {
            ArgumentNullException.ThrowIfNull(settings);

            if (settings.Width <= 0 || settings.Height <= 0)
                throw new InvalidOperationException("Window settings require positive dimensions.");

            WindowMode previousMode = Mode;
            if (previousMode == WindowMode.Windowed && settings.Mode != WindowMode.Windowed)
            {
                lastWindowedSize = clientExtent;
                lastWindowedPosition = window.Position.ToAbstraction();
            }

            window.Title = settings.Title;
            ApplyMode(settings.Mode, settings.Resizable);

            if (settings.Mode == WindowMode.Windowed)
            {
                Vec2I<int> size = previousMode == WindowMode.Windowed
                    ? new Vec2I<int>(settings.Width, settings.Height)
                    : lastWindowedSize;
                window.Size = size.ToSilk();
                window.Position = previousMode == WindowMode.Windowed
                    ? window.Position
                    : lastWindowedPosition.ToSilk();
                clientExtent = size;
                framebufferExtent = clientExtent;
            }
            else if (settings.Mode == WindowMode.Borderless)
            {
                Vec2I<int> monitorSize = GetMonitorSize();
                window.Position = GetMonitorOrigin().ToSilk();
                window.Size = monitorSize.ToSilk();
                clientExtent = monitorSize;
                framebufferExtent = clientExtent;
            }

            Mode = settings.Mode;
        }

        public WindowMode Mode { get; private set; } = WindowMode.Windowed;

        public void SetMode(WindowMode mode)
        {
            Apply(new WindowSettings
            {
                Title = window.Title,
                Width = lastWindowedSize.X,
                Height = lastWindowedSize.Y,
                Resizable = Mode != WindowMode.Fullscreen,
                Mode = mode
            });
        }

        private void ApplyMode(WindowMode mode, bool resizable)
        {
            window.WindowState = mode == WindowMode.Fullscreen
                ? Silk.NET.Windowing.WindowState.Fullscreen
                : Silk.NET.Windowing.WindowState.Normal;
            window.WindowBorder = mode == WindowMode.Borderless
                ? WindowBorder.Hidden
                : resizable ? WindowBorder.Resizable : WindowBorder.Fixed;
        }

        private Vec2I<int> GetMonitorSize()
        {
            if (window.Monitor is not { } monitor)
                throw new InvalidOperationException("No monitor is available for borderless window mode.");

            var size = monitor.Bounds.Size;
            if (size.X <= 0 || size.Y <= 0)
                throw new InvalidOperationException("The monitor has no valid display bounds.");

            return size.ToAbstraction();
        }

        private Vec2I<int> GetMonitorOrigin()
        {
            if (window.Monitor is not { } monitor)
                throw new InvalidOperationException("No monitor is available for borderless window mode.");

            return monitor.Bounds.Origin.ToAbstraction();
        }
        /// <inheritdoc />
        public bool IsOpen => state is not (EngineWindowState.Closed or EngineWindowState.Disposed) && !window.IsClosing;
        public bool       IsFocused => isFocused;
        public bool IsMinimized => framebufferExtent.X == 0 || framebufferExtent.Y == 0;
        public bool HasPendingResize => hasPendingResize;
        public EngineWindowState State => state;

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
            WindowId         id,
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
            Id = id;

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
                WindowState  = windowConfig.Mode == WindowMode.Fullscreen
                    ? Silk.NET.Windowing.WindowState.Fullscreen
                    : Silk.NET.Windowing.WindowState.Normal,
                WindowBorder = windowConfig.Mode == WindowMode.Borderless
                    ? WindowBorder.Hidden : WindowBorder.Resizable,
                API          = api
            };

            window = Silk.NET.Windowing.Window.Create(options);
            Mode = windowConfig.Mode;
            lastWindowedSize = new Vec2I<int>(windowConfig.Width, windowConfig.Height);
            lastWindowedPosition = window.Position.ToAbstraction();
            if (windowConfig.Mode == WindowMode.Borderless)
            {
                Vec2I<int> monitorSize = GetMonitorSize();
                window.Size = monitorSize.ToSilk();
                clientExtent = monitorSize;
                framebufferExtent = monitorSize;
            }
            if (windowConfig.Mode != WindowMode.Borderless)
                clientExtent = new Vec2I<int>(windowConfig.Width, windowConfig.Height);
            framebufferExtent = clientExtent;
            state = EngineWindowState.Configured;

            // ═══ 🔄 Forward Silk.NET lifecycle events to engine events
            window.Load    += OnWindowLoad;
            window.Update  += deltaTime => Updated?.Invoke(deltaTime);
            window.Render  += deltaTime => Rendered?.Invoke(deltaTime);
            window.Closing += OnWindowClosing;
            window.Resize  += OnWindowResize;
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
            inputContext = new SilkNetWindowInputContext(Id, window.CreateInput());
            state = EngineWindowState.Ready;

            Loaded?.Invoke();
        }

        private void OnWindowClosing()
        {
            state = EngineWindowState.Closing;
            OnClose?.Invoke();
            state = EngineWindowState.Closed;
        }

        private void OnWindowResize(Silk.NET.Maths.Vector2D<int> size)
        {
            clientExtent = size.ToAbstraction();
            framebufferExtent = clientExtent;
            hasPendingResize = true;
            OnResize?.Invoke(clientExtent);
            hasPendingResize = false;
            state = IsMinimized ? EngineWindowState.Suspended : EngineWindowState.Active;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // PUBLIC API
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Run()
        {
            state = EngineWindowState.Active;
            window.Run();
        }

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
            var bounds = monitor.Bounds;

            var centered = new Vec2I<int>(
                bounds.Origin.X + (bounds.Size.X - size.X) / 2,
                bounds.Origin.Y + (bounds.Size.Y - size.Y) / 2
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

        public void Dispose()
        {
            if (state == EngineWindowState.Disposed)
                return;

            state = EngineWindowState.Disposed;
            window.Dispose();
            Loaded = null;
            Updated = null;
            Rendered = null;
            OnClose = null;
            OnResize = null;
        }
    }
}
