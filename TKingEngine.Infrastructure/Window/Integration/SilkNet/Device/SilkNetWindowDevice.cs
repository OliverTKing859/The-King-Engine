using Silk.NET.Input;
using Silk.NET.Windowing;

using TKingEngine.Mathematics.Albredo.Vector2;

using TKingEngine.Internal.Window;
using TKingEngine.Internal.Window.Config;
using TKingEngine.Internal.Window.Context.Handle;
using TKingEngine.Internal.Window.Context.InputContext;
using TKingEngine.Internal.Window.Device;
using TKingEngine.Internal.Window.Platform;

using TKingEngine.Infrastructure.Window.Integration.OS;
using TKingEngine.Infrastructure.Window.Integration.SilkNet.Helpers;
using TKingEngine.Infrastructure.Window.Integration.SilkNet.Input;

using NativeWindowPlatform = TKingEngine.Internal.Window.Platform.IWindowPlatform;

namespace TKingEngine.Infrastructure.Window.Integration.SilkNet.Device
{
    /// <summary>Technical Silk.NET window resource and native event adapter.</summary>
    internal sealed class SilkNetWindowDevice : IWindowDevice, IWindowContext
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly IWindow              _window;
        private readonly NativeWindowPlatform _platform;
        private          IWindowInputContext? _inputContext;
        private          bool                 _isOpen    = true;
        private          int                  _closeRequested;
        private          int                  _loopExited;
        private          int                  _disposeStarted;
        private          int                  _disposed;
        private          bool                 _isFocused = true;
        private          bool                 _isResizable;
        private          bool                 _hasPendingResize;
        private          Vec2I<int>           _size;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public Vec2I<int> Position
        {
            get
            {
                return _window.Position.ToAbstraction();
            }
        }

        public Vec2I<int> ClientExtent
        {
            get
            {
                return _size;
            }
        }

        public bool IsResizable
        {
            get
            {
                return _isResizable;
            }
        }

        public bool IsOpen
        {
            get
            {
                return _isOpen && !_window.IsClosing;
            }
        }

        public bool IsCloseRequested => Volatile.Read(ref _closeRequested) != 0;

        public bool IsLoopExited => Volatile.Read(ref _loopExited) != 0;

        public bool IsDisposed => Volatile.Read(ref _disposed) != 0;

        public bool IsFocused
        {
            get
            {
                return _isFocused;
            }
        }

        public bool IsMinimized
        {
            get
            {
                return _size.X == 0 || _size.Y == 0;
            }
        }

        public bool HasPendingResize
        {
            get
            {
                return _hasPendingResize;
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // EVENTS
        // ════════════════════════════════════════════════════════════════════════════════
        public event Action?             Loaded;
        public event Action<double>?     Updated;
        public event Action<double>?     Rendered;
        public event Action?             CloseRequested;
        public event Action?             LoopExited;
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

            _window      = Silk.NET.Windowing.Window.Create(options);
            _platform    = WindowPlatformFactory.Create(_window);
            _size        = _window.Size.ToAbstraction();
            _isResizable = creation.Resizable;

            _window.Load         += OnWindowLoad;
            _window.Update       += OnWindowUpdate;
            _window.Render       += OnWindowRender;
            _window.Closing      += OnWindowClosing;
            _window.Resize       += OnWindowResize;
            _window.FocusChanged += OnWindowFocusChanged;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // WINDOW OPERATIONS
        // ════════════════════════════════════════════════════════════════════════════════
        public void Close()
        {
            if (IsDisposed)
                return;

            _window.Close();
        }

        public void Run()
        {
            try
            {
                _window.Run();
            }

            finally
            {
                Volatile.Write(ref _loopExited, 1);
                LoopExited?.Invoke();
            }
        }

        public void SetTitle(string title)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(title);
            _window.Title = title;
        }

        public void SetDecorated(bool decorated)
        {
            _platform.SetDecorated(decorated);
        }

        public void SetFullscreen(bool fullscreen)
        {
            _platform.SetFullscreen(fullscreen);
        }

        public void SetResizable(bool resizable)
        {
            _platform.SetResizable(resizable);

            _isResizable = resizable;
        }

        public void SetMonitorBounds()
        {
            _platform.SetMonitorBounds();
        }

        public void RestoreWindowedSize(Vec2I<int> requestedSize)
        {
            var bounds = _platform.GetBounds();

            _platform.SetBounds(bounds with { Size = requestedSize });
        }

        public void RestoreWindowedBounds(Vec2I<int> requestedPosition, Vec2I<int> requestedSize)
        {
            _platform.SetBounds(new WindowBounds(requestedPosition, requestedSize));
        }

        public bool TryCenter()
        {
            return _platform.TryCenter();
        }

        public INativeWindowHandle GetNativeHandle()
        {
            return _platform.GetNativeHandle();
        }

        public IWindowInputContext GetInput()
        {
            return _inputContext ?? throw new InvalidOperationException(
                "Input is unavailable before window load."
                );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RESOURCE DISPOSAL
        // ════════════════════════════════════════════════════════════════════════════════
        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposeStarted, 1) != 0)
                return;

            _window.Load         -= OnWindowLoad;
            _window.Update       -= OnWindowUpdate;
            _window.Render       -= OnWindowRender;
            _window.Closing      -= OnWindowClosing;
            _window.Resize       -= OnWindowResize;
            _window.FocusChanged -= OnWindowFocusChanged;

            if (_inputContext is SilkNetWindowInputContext)
            {
                // ═══ IInputContext is owned by the Silk. NET IWindow and disposed automatically
                // ═══ via _window.Dispose() below. Calling Native.Dispose() here while the window
                // ═══ is already in a closing/invalid state triggers ExecutionEngineException in
                // ═══ native code.
            }

            _inputContext = null;
            _isOpen       = false;

            _window.Dispose();
            Volatile.Write(ref _disposed, 1);

            Loaded         = null;
            Updated        = null;
            Rendered       = null;
            CloseRequested = null;
            LoopExited     = null;
            Resized        = null;
            FocusChanged   = null;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // NATIVE WINDOW EVENT HANDLERS
        // ════════════════════════════════════════════════════════════════════════════════
        private void OnWindowLoad()
        {
            // ═══ Silk. NET may expose its placeholder size before the native window
            // ═══ has completed loading. Refresh the client extent at the real load
            // ═══ boundary before the engine captures its initial baseline.
            _size         = _window.Size.ToAbstraction();
            _inputContext = new SilkNetWindowInputContext(_window.CreateInput());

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
            _isFocused = focused;
            FocusChanged?.Invoke(focused);
        }

        private void OnWindowClosing()
        {
            if (Interlocked.Exchange(ref _closeRequested, 1) != 0)
                return;

            _isOpen = false;
            CloseRequested?.Invoke();
        }

        private void OnWindowResize(Silk.NET.Maths.Vector2D<int> value)
        {
            _size             = value.ToAbstraction();
            _hasPendingResize = true;
            Resized?.Invoke(_size);
            _hasPendingResize = false;
        }

    }
}
