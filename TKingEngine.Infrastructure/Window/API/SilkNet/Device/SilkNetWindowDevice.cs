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
        private readonly Thread ownerThread;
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
                RequireOwnerThread();
                return window.Position.ToAbstraction();
            }
        }

        public Vec2I<int> ClientExtent
        {
            get
            {
                RequireOwnerThread();
                return size;
            }
        }

        public bool IsResizable
        {
            get
            {
                RequireOwnerThread();
                return isResizable;
            }
        }

        public bool IsOpen
        {
            get
            {
                RequireOwnerThread();
                return isOpen && !window.IsClosing;
            }
        }

        public bool IsFocused
        {
            get
            {
                RequireOwnerThread();
                return isFocused;
            }
        }

        public bool IsMinimized
        {
            get
            {
                RequireOwnerThread();
                return size.X == 0 || size.Y == 0;
            }
        }

        public bool HasPendingResize
        {
            get
            {
                RequireOwnerThread();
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
            ownerThread = Thread.CurrentThread;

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
            RequireOwnerThread();
            window.Close();
        }

        public void Run()
        {
            RequireOwnerThread();
            window.Run();
        }

        public void SetTitle(string title)
        {
            RequireOwnerThread();
            ArgumentException.ThrowIfNullOrWhiteSpace(title);
            window.Title = title;
        }

        public void SetDecorated(bool decorated)
        {
            RequireOwnerThread();
            platform.SetDecorated(decorated);
        }

        public void SetFullscreen(bool fullscreen)
        {
            RequireOwnerThread();
            platform.SetFullscreen(fullscreen);
        }

        public void SetResizable(bool resizable)
        {
            RequireOwnerThread();
            platform.SetResizable(resizable);

            isResizable = resizable;
        }

        public void SetMonitorBounds()
        {
            RequireOwnerThread();
            platform.SetMonitorBounds();
        }

        public void RestoreWindowedSize(Vec2I<int> requestedSize)
        {
            RequireOwnerThread();
            var bounds = platform.GetBounds();

            platform.SetBounds(bounds with { Size = requestedSize });
        }

        public void RestoreWindowedBounds(Vec2I<int> requestedPosition, Vec2I<int> requestedSize)
        {
            RequireOwnerThread();
            platform.SetBounds(new WindowBounds(requestedPosition, requestedSize));
        }

        public bool TryCenter()
        {
            RequireOwnerThread();
            return platform.TryCenter();
        }

        public INativeWindowHandle GetNativeHandle()
        {
            RequireOwnerThread();
            return platform.GetNativeHandle();
        }

        public IWindowInputContext GetInput()
        {
            RequireOwnerThread();
            return inputContext ?? throw new InvalidOperationException("Input is unavailable before window load.");
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // NATIVE WINDOW EVENT HANDLERS
        // ════════════════════════════════════════════════════════════════════════════════
        private void OnWindowLoad()
        {
            RequireOwnerThread();
            // Silk.NET may expose its placeholder size before the native window
            // has completed loading. Refresh the client extent at the real load
            // boundary before the engine captures its initial baseline.
            size         = window.Size.ToAbstraction();
            inputContext = new SilkNetWindowInputContext(window.CreateInput());

            Loaded?.Invoke();
        }

        private void OnWindowUpdate(double delta)
        {
            RequireOwnerThread();
            Updated?.Invoke(delta);
        }

        private void OnWindowRender(double delta)
        {
            RequireOwnerThread();
            Rendered?.Invoke(delta);
        }

        private void OnWindowFocusChanged(bool focused)
        {
            RequireOwnerThread();
            isFocused = focused;
            FocusChanged?.Invoke(focused);
        }

        private void OnWindowClosing()
        {
            RequireOwnerThread();
            isOpen = false;
            CloseRequested?.Invoke();
        }

        private void OnWindowResize(Silk.NET.Maths.Vector2D<int> value)
        {
            RequireOwnerThread();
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
            RequireOwnerThread();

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

        private void RequireOwnerThread()
        {
            if (!ReferenceEquals(Thread.CurrentThread, ownerThread))
            {
                throw new InvalidOperationException(
                    $"Silk.NET window access must run on its creating platform thread "
                    + $"({ownerThread.ManagedThreadId}); current thread is {Environment.CurrentManagedThreadId}.");
            }
        }
    }
}
