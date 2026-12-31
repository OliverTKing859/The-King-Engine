using Silk.NET.Windowing;

using TKingEngine.Internal.Window.Context.Handle;
using TKingEngine.Internal.Window.Platform;

using TKingEngine.Infrastructure.Window.Integration.SilkNet.Helpers;
using TKingEngine.Infrastructure.Window.Integration.SilkNet.NativeHandle;

using NativeWindowPlatform = TKingEngine.Internal.Window.Platform.IWindowPlatform;

namespace TKingEngine.Infrastructure.Window.Integration.SilkNet.Platform
{
    /// <summary>Provides native window capabilities through Silk.NET.</summary>
    internal class SilkNetWindowPlatform : NativeWindowPlatform
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        protected readonly IWindow Window;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public SilkNetWindowPlatform(IWindow window)
        {
            Window = window ?? throw new ArgumentNullException(nameof(window));
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // WINDOW BOUNDS AND PLATFORM OPERATIONS
        // ════════════════════════════════════════════════════════════════════════════════
        public WindowBounds GetBounds()
            => new(Window.Position.ToAbstraction(), Window.Size.ToAbstraction());

        public INativeWindowHandle GetNativeHandle()
        {
            if (Window.Native is not { } native)
                throw new InvalidOperationException(
                    "The native window is not initialized."
                    );

            return new SilkNetNativeWindowHandle(native);
        }

        public virtual void SetBounds(WindowBounds bounds)
        {
            Window.Position = bounds.Position.ToSilk();
            Window.Size     = bounds.Size.ToSilk();
        }

        public virtual void SetDecorated(bool decorated)
            => Window.WindowBorder = decorated ? WindowBorder.Resizable : WindowBorder.Hidden;

        public virtual void SetResizable(bool resizable)
            => Window.WindowBorder = resizable ? WindowBorder.Resizable : WindowBorder.Fixed;

        public virtual void SetFullscreen(bool fullscreen)
            => Window.WindowState = fullscreen
                ? WindowState.Fullscreen
                : WindowState.Normal;

        public virtual void SetMonitorBounds()
        {
            if (Window.Monitor is not { } monitor)
                throw new InvalidOperationException(
                    "No monitor is associated with the native window."
                    );

            Window.Position = monitor.Bounds.Origin;
            Window.Size     = monitor.Bounds.Size;
        }

        public virtual bool TryCenter()
        {
            if (Window.Monitor is not { } monitor)
                return false;

            var size        = Window.Size;
            var bounds      = monitor.Bounds;

            Window.Position = new Silk.NET.Maths.Vector2D<int>(
                bounds.Origin.X + (bounds.Size.X - size.X) / 2,
                bounds.Origin.Y + (bounds.Size.Y - size.Y) / 2
                );

            return true;
        }
    }
}
