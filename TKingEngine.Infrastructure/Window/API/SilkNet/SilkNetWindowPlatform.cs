using System;
using Silk.NET.Windowing;

using TKingEngine.API.Module.Window;
using TKingEngine.Infrastructure.Window.API.SilkNet.Helpers;
using TKingEngine.Infrastructure.Window.API.SilkNet.NativeHandle;
using TKingEngine.Internal.Window.Context.Handle;
using TKingEngine.Internal.Window.Platform;

namespace TKingEngine.Infrastructure.Window.API.SilkNet
{
    /// <summary>
    /// Applies TKE window modes through Silk.NET without exposing Silk.NET to the module layer.
    /// </summary>
    internal sealed class SilkNetWindowPlatform : TKingEngine.Internal.Window.Platform.IWindowPlatform
    {
        private readonly Silk.NET.Windowing.IWindow window;
        private WindowPlatformMonitor? borderlessMonitor;

        public SilkNetWindowPlatform(Silk.NET.Windowing.IWindow window)
        {
            this.window = window ?? throw new ArgumentNullException(nameof(window));
        }

        public WindowedWindowState CaptureWindowedState()
            => new(window.Position.ToAbstraction(), window.Size.ToAbstraction());

        public INativeWindowHandle GetNativeHandle()
        {
            if (window.Native is not { } native)
                throw new InvalidOperationException(
                    "Cannot retrieve the native window handle before the window is initialized.");

            return new SilkNetNativeWindowHandle(native);
        }

        public void ApplyMode(
            WindowMode mode,
            WindowedWindowState windowedState,
            bool resizable)
        {
            switch (mode)
            {
                case WindowMode.Windowed:
                    window.WindowState = Silk.NET.Windowing.WindowState.Normal;
                    window.WindowBorder = resizable ? WindowBorder.Resizable : WindowBorder.Fixed;
                    window.Size = windowedState.Size.ToSilk();
                    window.Position = windowedState.Position.ToSilk();
                    break;

                case WindowMode.BorderlessWindowed:
                    window.WindowState = Silk.NET.Windowing.WindowState.Normal;
                    window.WindowBorder = WindowBorder.Hidden;
                    window.Size = windowedState.Size.ToSilk();
                    window.Position = windowedState.Position.ToSilk();
                    break;

                case WindowMode.BorderlessFullscreen:
                    window.WindowState = Silk.NET.Windowing.WindowState.Normal;
                    window.WindowBorder = WindowBorder.Hidden;
                    RefreshBorderlessBounds();
                    break;

                case WindowMode.Fullscreen:
                    window.WindowBorder = WindowBorder.Fixed;
                    window.WindowState = Silk.NET.Windowing.WindowState.Fullscreen;
                    break;

                case WindowMode.ExclusiveFullscreen:
                    throw new NotSupportedException(
                        "ExclusiveFullscreen is not supported by the current Silk.NET window platform.");

                default:
                    throw new ArgumentOutOfRangeException(nameof(mode), mode, "Unsupported window mode.");
            }
        }

        internal void LeaveFullscreen()
        {
            if (window.WindowState == Silk.NET.Windowing.WindowState.Fullscreen)
                window.WindowState = Silk.NET.Windowing.WindowState.Normal;
        }

        public bool RefreshBorderlessBounds()
        {
            if (window.Monitor is not { } monitor)
            {
                borderlessMonitor = null;
                return false;
            }

            var currentMonitor = new WindowPlatformMonitor(
                monitor.Bounds.Origin.ToAbstraction(),
                monitor.Bounds.Size.ToAbstraction());

            var origin = monitor.Bounds.Origin;
            var size = monitor.Bounds.Size;
            bool changed = borderlessMonitor != currentMonitor
                        || window.Position != origin
                        || window.Size != size;

            if (!changed)
                return false;

            window.Position = origin;
            window.Size = size;
            borderlessMonitor = currentMonitor;
            return true;
        }

        public bool TryCenter()
        {
            if (window.Monitor is not { } monitor)
                return false;

            var size = window.Size;
            var bounds = monitor.Bounds;
            window.Position = new Silk.NET.Maths.Vector2D<int>(
                bounds.Origin.X + (bounds.Size.X - size.X) / 2,
                bounds.Origin.Y + (bounds.Size.Y - size.Y) / 2);
            return true;
        }
    }
}
