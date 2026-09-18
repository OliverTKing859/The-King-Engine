using System;

using TKingEngine.API.Module.Window;
using TKingEngine.Infrastructure.Window.API.SilkNet;
using TKingEngine.Internal.Window.Context.Handle;
using TKingEngine.Internal.Window.Platform;

namespace TKingEngine.Infrastructure.Window.Platform.Linux.Wayland
{
    /// <summary>
    /// Applies only the Window operations that a Wayland client can request safely.
    /// </summary>
    internal sealed class LinuxWaylandWindowPlatform : IWindowPlatform
    {
        private readonly SilkNetWindowPlatform silkPlatform;

        public LinuxWaylandWindowPlatform(Silk.NET.Windowing.IWindow window)
        {
            silkPlatform = new SilkNetWindowPlatform(
                window ?? throw new ArgumentNullException(nameof(window)));
        }

        public WindowedWindowState CaptureWindowedState()
            => silkPlatform.CaptureWindowedState();

        public INativeWindowHandle GetNativeHandle()
            => silkPlatform.GetNativeHandle();

        public void ApplyMode(
            WindowMode mode,
            WindowedWindowState windowedState,
            bool resizable)
        {
            if (mode == WindowMode.BorderlessFullscreen)
                throw new PlatformNotSupportedException(
                    "Wayland cannot guarantee the TKE BorderlessFullscreen contract: global bounds and position are compositor-controlled.");

            silkPlatform.ApplyMode(mode, windowedState, resizable);
        }

        public bool RefreshBorderlessBounds()
        {
            // BorderlessFullscreen is intentionally rejected; no X11-style workaround is used.
            return false;
        }

        public bool TryCenter()
            => false;
    }
}
