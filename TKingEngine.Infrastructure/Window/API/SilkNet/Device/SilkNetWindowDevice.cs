using System;
using System.Threading;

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
        private bool hasPendingResize;
        private Vec2I<int> size;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public Vec2I<int> Position
        {
            get
            {
                return window.Position.ToAbstraction();
            }
        }

        public Vec2I<int> ClientExtent
        {
            get
            {
                return size;
            }
        }

        public bool IsResizable
        {
            get
            {
                return isResizable;
            }
        }

        public bool IsOpen
        {
            get
            {
                return isOpen && !window.IsClosing;
            }
        }

        public bool IsFocused
        {
            get
            {
                return isFocused;
            }
        }

        public bool IsMinimized
        {
            get
            {
                return size.X == 0 || size.Y == 0;
            }
        }

        public bool HasPendingResize
        {
            get
            {
                return hasPendingResize;
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // EVENTS
        // ════════════════════════════════════════════════════════════════════════════════
        public event Action?             Loaded;
        public event Action<double>?     Updated;
        public event Action<double>?     Rendered;
        public event Action?             CloseRequested;
        public event Action<Vec2I<int>>? Resized;
        public event Action<bool>?       FocusChanged;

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
            window.Update       += OnWindowUpdate;
            window.Render       += OnWindowRender;
            window.Closing      += OnWindowClosing;
            window.Resize       += OnWindowResize;
            window.FocusChanged += OnWindowFocusChanged;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // WINDOW OPERATIONS
        // ════════════════════════════════════════════════════════════════════════════════
        public void Close()
        {
            window.Close();
        }

        public void Run()
        {
            window.Run();
        }

        public void SetTitle(string title)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(title);
            window.Title = title;
        }

        public void SetDecorated(bool decorated)
        {
            platform.SetDecorated(decorated);
        }

        public void SetFullscreen(bool fullscreen)
        {
            platform.SetFullscreen(fullscreen);
        }

        public void SetResizable(bool resizable)
        {
            platform.SetResizable(resizable);

            isResizable = resizable;
        }

        public void SetMonitorBounds()
        {
            platform.SetMonitorBounds();
        }

        public void RestoreWindowedSize(Vec2I<int> requestedSize)
        {
            var bounds = platform.GetBounds();

            platform.SetBounds(bounds with { Size = requestedSize });
        }

        public void RestoreWindowedBounds(Vec2I<int> requestedPosition, Vec2I<int> requestedSize)
        {
            platform.SetBounds(new WindowBounds(requestedPosition, requestedSize));
        }

        public bool TryCenter()
        {
            return platform.TryCenter();
        }

        public INativeWindowHandle GetNativeHandle()
        {
            return platform.GetNativeHandle();
        }

        public IWindowInputContext GetInput()
        {
            return inputContext ?? throw new InvalidOperationException("Input is unavailable before window load.");
        }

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

        private void OnWindowUpdate(double delta)
        {
            Updated?.Invoke(delta);
        }

        private void OnWindowRender(double delta)
        {
            Rendered?.Invoke(delta);
        }

        private void OnWindowFocusChanged(bool focused)
        {
            isFocused = focused;
            FocusChanged?.Invoke(focused);
        }

        private void OnWindowClosing()
        {
            isOpen = false;
            CloseRequested?.Invoke();
        }

        private void OnWindowResize(Silk.NET.Maths.Vector2D<int> value)
        {
            size             = value.ToAbstraction();
            hasPendingResize = true;
            Resized?.Invoke(size);
            hasPendingResize = false;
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
            FocusChanged   = null;
        }

    }
}
