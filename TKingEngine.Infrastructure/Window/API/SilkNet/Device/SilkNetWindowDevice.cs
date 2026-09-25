using System;

using Silk.NET.Input;
using Silk.NET.Windowing;

using TKingEngine.Infrastructure.Window.API.SilkNet.Helpers;
using TKingEngine.Infrastructure.Window.API.SilkNet.Input;
using TKingEngine.Infrastructure.Window.API.OS;

using TKingEngine.Internal.Window;
using TKingEngine.Internal.Window.Config;
using TKingEngine.Internal.Window.Context.Handle;
using TKingEngine.Internal.Window.Context.InputContext;
using TKingEngine.Internal.Window.Device;
using TKingEngine.Internal.Window.Platform;

using TKingEngine.Mathematics.Albredo.Vector2;

using NativeWindowPlatform = TKingEngine.Internal.Window.Platform.IWindowPlatform;

namespace TKingEngine.Infrastructure.Window.API.SilkNet.Device
{
    /// <summary>Technical Silk.NET window resource and native event adapter.</summary>
    internal sealed class SilkNetWindowDevice : IWindowDevice, IWindowContext
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly IWindow window;
        private readonly NativeWindowPlatform platform;
        private IWindowInputContext? inputContext;
        private bool isOpen    = true;
        private bool isFocused = true;
        private bool isResizable;
        private Vec2I<int> size;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public Vec2I<int> Position     => window.Position.ToAbstraction();
        public Vec2I<int> ClientExtent => size;
        public bool IsResizable        => isResizable;
        public bool IsOpen             => isOpen && !window.IsClosing;
        public bool IsFocused          => isFocused;
        public bool IsMinimized        => size.X == 0 || size.Y == 0;
        public bool HasPendingResize   { get; private set; }

        // ════════════════════════════════════════════════════════════════════════════════
        // EVENTS
        // ════════════════════════════════════════════════════════════════════════════════
        public event Action?             Loaded;
        public event Action<double>?     Updated;
        public event Action<double>?     Rendered;
        public event Action?             CloseRequested;
        public event Action<Vec2I<int>>? Resized;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public SilkNetWindowDevice(WindowCreationData creation)
        {
            ArgumentNullException.ThrowIfNull(creation);

            var options = WindowOptions.Default with
            {
                Title        = creation.Title,
                Size         = creation.Size.ToSilk(),
                WindowState  = WindowState.Normal,
                WindowBorder = creation.Resizable ? WindowBorder.Resizable : WindowBorder.Fixed,
                API          = GraphicsAPI.None
            };

            window      = Silk.NET.Windowing.Window.Create(options);
            platform    = WindowPlatformFactory.Create(window);
            size        = window.Size.ToAbstraction();
            isResizable = creation.Resizable;

            window.Load         += OnWindowLoad;
            window.Update       += delta => Updated?.Invoke(delta);
            window.Render       += delta => Rendered?.Invoke(delta);
            window.Closing      += OnWindowClosing;
            window.Resize       += OnWindowResize;
            window.FocusChanged += focused => isFocused = focused;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // WINDOW OPERATIONS
        // ════════════════════════════════════════════════════════════════════════════════
        public void Close()
            => window.Close();

        public void Run()
            => window.Run();

        public void SetDecorated(bool decorated)
            => platform.SetDecorated(decorated);

        public void SetFullscreen(bool fullscreen)
            => platform.SetFullscreen(fullscreen);

        public void SetResizable(bool resizable)
        {
            platform.SetResizable(resizable);

            isResizable = resizable;
        }

        public void SetMonitorBounds()
            => platform.SetMonitorBounds();

        public void RestoreWindowedSize(Vec2I<int> requestedSize)
        {
            var bounds = platform.GetBounds();

            platform.SetBounds(bounds with { Size = requestedSize });
        }

        public void RestoreWindowedBounds(Vec2I<int> requestedPosition, Vec2I<int> requestedSize)
            => platform.SetBounds(new WindowBounds(requestedPosition, requestedSize));

        public bool TryCenter()
            => platform.TryCenter();

        public INativeWindowHandle GetNativeHandle()
            => platform.GetNativeHandle();

        public IWindowInputContext GetInput()
            => inputContext ?? throw new InvalidOperationException("Input is unavailable before window load.");

        // ════════════════════════════════════════════════════════════════════════════════
        // NATIVE WINDOW EVENT HANDLERS
        // ════════════════════════════════════════════════════════════════════════════════
        private void OnWindowLoad()
        {
            // Silk.NET may expose its placeholder size before the native window
            // has completed loading. Refresh the client extent at the real load
            // boundary before the engine captures its initial baseline.
            size         = window.Size.ToAbstraction();
            inputContext = new SilkNetWindowInputContext(window.CreateInput());

            Loaded?.Invoke();
        }

        private void OnWindowClosing()
        {
            isOpen = false;
            CloseRequested?.Invoke();
        }

        private void OnWindowResize(Silk.NET.Maths.Vector2D<int> value)
        {
            size             = value.ToAbstraction();
            HasPendingResize = true;
            Resized?.Invoke(size);
            HasPendingResize = false;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RESOURCE DISPOSAL
        // ════════════════════════════════════════════════════════════════════════════════
        public void Dispose()
        {
            if (inputContext is SilkNetWindowInputContext silkInput)
                silkInput.Native.Dispose();

            inputContext = null;
            isOpen       = false;

            window.Dispose();

            Loaded         = null;
            Updated        = null;
            Rendered       = null;
            CloseRequested = null;
            Resized        = null;
        }
    }
}
