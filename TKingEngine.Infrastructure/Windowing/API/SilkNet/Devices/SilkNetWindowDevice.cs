using Silk.NET.Input;
using Silk.NET.Windowing;

using System;

using TKingEngine.Abstractions.Core.Mathematics;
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

using EngineWindow =
    TKingEngine.Abstractions.Module.Window.API.IWindow;

using SilkNetWindow =
    Silk.NET.Windowing.IWindow;

namespace TKingEngine.Infrastructure.Windowing.API.SilkNet.Window
{
    /// <summary>
    ///     🧭 Provides conversion extensions between the engine's
    ///     independent <see cref="Vec2D{T}"/> math type and the native
    ///     vector struct required by Silk.NET's windowing API
    ///     (<c>Silk.NET.Windowing</c>).
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         ⚠️ This adapter exists ONLY because Silk.NET's windowing
    ///         surface (<c>IWindow.Size</c>, <c>IWindow.Position</c>,
    ///         <c>WindowOptions.Size</c>) is typed against
    ///         <c>Silk.NET.Maths.Vector2D&lt;T&gt;</c>. It is NOT a
    ///         reintroduction of Silk.NET.Maths as the engine's math
    ///         library — the engine's own <see cref="Vec2D{T}"/>
    ///         remains the single source of truth everywhere else.
    ///     </para>
    ///     <para>
    ///         This class must stay confined to the
    ///         <c>Infrastructure.Windowing.API.SilkNet</c> boundary and
    ///         must never be referenced from Core or Abstractions.
    ///     </para>
    /// </remarks>
    internal sealed class SilkNetWindowDevice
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
        private readonly SilkNetWindow window;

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
        /// <summary>📦 Gets the current window size.</summary>
        public Vec2D<int> Size   => window.Size.ToAbstraction();

        /// <summary>📦 Gets a value indicating whether the window is open.</summary>
        public bool       IsOpen => !window.IsClosing;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     ⚙️ Initializes a new Silk.NET window instance and
        ///     configures the graphics backend integration.
        /// </summary>
        /// <param name="windowConfig">Backend-independent window configuration (title, size, etc.).</param>
        /// <param name="rendererConfig">Backend-independent renderer configuration (VSync, etc.).</param>
        /// <param name="graphicsSettings">Graphics backend settings (OpenGL / Vulkan).</param>
        /// <param name="logger">The <see cref="ILogger"/> instance for logging.</param>
        public SilkNetWindowDevice(
            WindowConfig            windowConfig,
            RendererConfig          rendererConfig,
            GraphicsBackendSettings graphicsSettings,
            ILogger                 logger
            )
        {
            this.logger = logger;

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
                Size         = new Vec2D<int>(windowConfig.Width, windowConfig.Height).ToSilk(),
                VSync        = rendererConfig.VSync,
                WindowState  = windowConfig.Fullscreen ? WindowState.Fullscreen : WindowState.Normal,
                WindowBorder = windowConfig.Borderless ? WindowBorder.Hidden : WindowBorder.Resizable,
                API          = api
            };

            window = Silk.NET.Windowing.Window.Create(options);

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
        // NATIVE HANDLE
        // ════════════════════════════════════════════════════════════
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

            return new SilkNetNativeWindowHandle(
                native
            );
        }

        // ════════════════════════════════════════════════════════════
        // INPUT CONTEXT
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public IWindowInputContext CreateInput()
            => new SilkNetWindowInputContext(window.CreateInput());
    }
}
