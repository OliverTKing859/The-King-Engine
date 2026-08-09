using Silk.NET.Input;
using Silk.NET.Windowing;

using System;

using TKingEngine.Abstractions.Infrastructure.Graphics.API.OpenGL.Settings;
using TKingEngine.Abstractions.Infrastructure.Graphics.API.Vulkan.Settings;
using TKingEngine.Abstractions.Infrastructure.Graphics.Backend.Config;
using TKingEngine.Abstractions.Infrastructure.Graphics.Backend.Settings;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Infrastructure.Windowing.Backend.Config;
using TKingEngine.Abstractions.Module.Window.Handle;
using TKingEngine.Abstractions.Module.Window.InputContext;

using TKingEngine.Infrastructure.Windowing.API.SilkNet.Helpers;
using TKingEngine.Infrastructure.Windowing.API.SilkNet.InputContext;
using TKingEngine.Infrastructure.Windowing.API.SilkNet.NativeHandle;

using TKingEngine.Mathematics.Albredo.Vector2;

using EngineWindow =
    TKingEngine.Abstractions.Module.Window.API.IWindow;

using SilkNetWindow =
    Silk.NET.Windowing.IWindow;

namespace TKingEngine.Infrastructure.Windowing.API.SilkNet.Window
{
    /// <summary>
    ///     🪟 Concrete windowing device implementation utilizing Silk.NET as the underlying platform backend.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         ⚙️ Concrete Silk.NET adapter responsible for native window creation, lifecycle forwarding, graphics backend configuration and platform resource exposure.
    ///     </para>
    ///     <para>
    ///         The primary lifecycle phases of the native window map directly to engine event delegations:
    ///         <list type="number">
    ///             <item>
    ///                 <term><see cref="Loaded"/></term>
    ///                 <description>🟢 <i>Triggered when the native window finish loading resources.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Updated"/></term>
    ///                 <description>⌛ <i>Invoked on every frame delta update step.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Rendered"/></term>
    ///                 <description>🖥️ <i>Invoked during the rendering pass step.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="OnResize"/></term>
    ///                 <description>📦 <i>Dispatched when window dimension boundaries change.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="OnClose"/></term>
    ///                 <description>🧹 <i>Dispatched when the window lifecycle is terminating.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///     <para>
    ///         ⛔ Main Thread Only:
    ///         All window creation, pump execution, centering, and rendering calls must occur on the main execution thread.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related components:</i>
    ///         <seealso cref="EngineWindow"/>
    ///         <seealso cref="SilkNetNativeWindowHandle"/>
    ///         <seealso cref="SilkNetWindowInputContext"/>
    ///     </para>
    /// </remarks>
    internal sealed class SilkNetWindowDevice : EngineWindow
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Logging service instance for diagnostics.</i></summary>
        private readonly        ILogger     logger;
        /// <summary>📦 <i>Log category for window infrastructure operations.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Window;
        /// <summary>🧭 <i>Log context string for Silk.NET windowing operations.</i></summary>
        private static readonly string      LogContext  = "SilkNET";

        /// <summary>🛠️ <i>Underlying Silk.NET native window instance.</i></summary>
        private readonly SilkNetWindow        window;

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
        /// <summary>📦 Current window dimension extent in pixels.</summary>
        public Vec2I<int> Size   => window.Size.ToAbstraction();

        /// <summary>🔼 Indicates whether the window is currently open and running.</summary>
        public bool       IsOpen => !window.IsClosing;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="SilkNetWindowDevice"/> class.
        /// </summary>
        /// <remarks>
        ///     Configures native windowing options, matches hardware graphics API parameters (OpenGL/Vulkan), 
        ///     instantiates the native Silk.NET surface, and registers event forwarding callbacks.
        /// </remarks>
        /// <param name="windowConfig">📦 <i>Configuration specifications for window state and dimensions.</i></param>
        /// <param name="rendererConfig">⚙️ <i>Renderer settings including VSync toggles.</i></param>
        /// <param name="graphicsSettings">🛠️ <i>Target graphics backend setup parameters.</i></param>
        /// <param name="logger">🖨️ <i>Logging context provider.</i></param>
        /// <exception cref="ArgumentException">Thrown when an unsupported graphics settings type is supplied.</exception>
        public SilkNetWindowDevice(
            WindowConfig            windowConfig,
            GraphicsConfig          rendererConfig,
            GraphicsBackendSettings graphicsSettings,
            ILogger                 logger
            )
        {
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

                logger.Error(
                    LogCategory,
                    LogContext,
                    $"Unsupported graphics backend settings type '{graphicsSettings.GetType().Name}'."
                );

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
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // ON WINDOW LOAD
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🟢 Initializes the window-associated Silk.NET input context after the native
        ///     window has completed its initialization phase.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         Silk.NET requires the underlying native window/view to be fully
        ///         initialized before <see cref="SilkNetWindow.CreateInput"/> can be called.
        ///     </para>
        ///     <para>
        ///         The input context is therefore created during the window's
        ///         <c>Load</c> lifecycle event rather than during construction.
        ///     </para>
        ///     <para>
        ///         The engine <see cref="Loaded"/> event is invoked only after the input 
        ///         context has been successfully created, ensuring that dependent systems 
        ///         can safely access <see cref="GetInput"/> during their initialization. 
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

            var size = window.Size;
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

            return new SilkNetNativeWindowHandle(native);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // INPUT CONTEXT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public IWindowInputContext GetInput()
        {
            ArgumentNullException.ThrowIfNull(inputContext);
            return inputContext;
        }
    }
}
