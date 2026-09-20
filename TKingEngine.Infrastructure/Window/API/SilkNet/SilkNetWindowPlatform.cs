using System;
using Silk.NET.Windowing;
using TKingEngine.Infrastructure.Window.API.SilkNet.Helpers;
using TKingEngine.Infrastructure.Window.API.SilkNet.NativeHandle;
using TKingEngine.Internal.Window.Context.Handle;
using TKingEngine.Internal.Window.Platform;
using NativeWindowPlatform = TKingEngine.Internal.Window.Platform.IWindowPlatform;

namespace TKingEngine.Infrastructure.Window.API.SilkNet
{
    /// <summary>Provides native window capabilities through Silk.NET.</summary>
    internal class SilkNetWindowPlatform : NativeWindowPlatform
    {
        protected readonly Silk.NET.Windowing.IWindow Window;

        public SilkNetWindowPlatform(Silk.NET.Windowing.IWindow window)
        {
            Window = window ?? throw new ArgumentNullException(nameof(window));
        }

        public WindowBounds GetBounds()
            => new(Window.Position.ToAbstraction(), Window.Size.ToAbstraction());

        public INativeWindowHandle GetNativeHandle()
        {
            if (Window.Native is not { } native)
                throw new InvalidOperationException("The native window is not initialized.");

            return new SilkNetNativeWindowHandle(native);
        }

        public void SetBounds(WindowBounds bounds)
        {
            Window.Position = bounds.Position.ToSilk();
            Window.Size = bounds.Size.ToSilk();
        }

        public void SetDecorated(bool decorated)
            => Window.WindowBorder = decorated ? WindowBorder.Resizable : WindowBorder.Hidden;

        public void SetResizable(bool resizable)
            => Window.WindowBorder = resizable ? WindowBorder.Resizable : WindowBorder.Fixed;

        public void SetFullscreen(bool fullscreen)
            => Window.WindowState = fullscreen
                ? Silk.NET.Windowing.WindowState.Fullscreen
                : Silk.NET.Windowing.WindowState.Normal;

        public bool TryCenter()
        {
            if (Window.Monitor is not { } monitor)
                return false;

            var size = Window.Size;
            var bounds = monitor.Bounds;
            Window.Position = new Silk.NET.Maths.Vector2D<int>(
                bounds.Origin.X + (bounds.Size.X - size.X) / 2,
                bounds.Origin.Y + (bounds.Size.Y - size.Y) / 2);
            return true;
        }
    }
}
