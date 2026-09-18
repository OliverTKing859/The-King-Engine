using System;

using TKingEngine.API.Module.Window;
using TKingEngine.Internal.Window.Context.Handle;
using TKingEngine.Internal.Window.Platform;

namespace TKingEngine.Infrastructure.Window.Platform.Linux
{
    /// <summary>
    /// Selects the Linux windowing model exposed by the concrete Silk.NET window.
    /// </summary>
    internal sealed class LinuxWindowPlatform : IWindowPlatform
    {
        private readonly Silk.NET.Windowing.IWindow window;
        private readonly API.SilkNet.SilkNetWindowPlatform silkPlatform;
        private IWindowPlatform? nativePlatform;

        public LinuxWindowPlatform(Silk.NET.Windowing.IWindow window)
        {
            this.window = window ?? throw new ArgumentNullException(nameof(window));
            silkPlatform = new API.SilkNet.SilkNetWindowPlatform(window);
        }

        public WindowedWindowState CaptureWindowedState()
            => silkPlatform.CaptureWindowedState();

        public INativeWindowHandle GetNativeHandle()
            => Resolve().GetNativeHandle();

        public void ApplyMode(
            WindowMode mode,
            WindowedWindowState windowedState,
            bool resizable)
            => Resolve().ApplyMode(mode, windowedState, resizable);

        public bool RefreshBorderlessBounds()
            => Resolve().RefreshBorderlessBounds();

        public bool TryCenter()
            => Resolve().TryCenter();

        private IWindowPlatform Resolve()
        {
            if (nativePlatform is not null)
                return nativePlatform;

            INativeWindowHandle handle = silkPlatform.GetNativeHandle();

            if (handle.XWindow is not null && handle.Display is not null)
            {
                nativePlatform = new X11.LinuxX11WindowPlatform(window);
                return nativePlatform;
            }

            if (handle.WaylandSurface is not null && handle.WaylandDisplay is not null)
            {
                nativePlatform = new Wayland.LinuxWaylandWindowPlatform(window);
                return nativePlatform;
            }

            throw new PlatformNotSupportedException(
                "The Linux Silk.NET window exposes neither an X11 nor a Wayland native handle.");
        }
    }
}
