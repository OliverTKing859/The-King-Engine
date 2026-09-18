using System;
using System.Runtime.InteropServices;

using TKingEngine.API.Module.Window;
using TKingEngine.Infrastructure.Window.API.SilkNet;
using TKingEngine.Infrastructure.Window.API.SilkNet.Helpers;
using TKingEngine.Internal.Window.Context.Handle;
using TKingEngine.Internal.Window.Platform;

namespace TKingEngine.Infrastructure.Window.Platform.Linux.X11
{
    /// <summary>Applies X11 decoration and geometry requests for one X11 window.</summary>
    /// <remarks>
    /// The window manager remains authoritative. X11 requests are deliberately
    /// limited to the Motif decoration hint and the concrete window bounds.
    /// No EWMH fullscreen, above, or stays-on-top state is requested.
    /// </remarks>
    internal sealed class LinuxX11WindowPlatform : IWindowPlatform
    {
        private const int PropModeReplace = 0;
        private const ulong MwmHintsDecorations = 1UL << 1;

        private readonly Silk.NET.Windowing.IWindow window;
        private readonly SilkNetWindowPlatform silkPlatform;
        private MotifWmHints? originalHints;
        private bool decorationStateCaptured;
        private WindowPlatformMonitor? borderlessMonitor;

        public LinuxX11WindowPlatform(Silk.NET.Windowing.IWindow window)
        {
            this.window = window ?? throw new ArgumentNullException(nameof(window));
            silkPlatform = new SilkNetWindowPlatform(window);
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
            {
                CaptureDecorationHints();

                try
                {
                    SetDecorations(false);
                    silkPlatform.ApplyMode(mode, windowedState, resizable);
                    SetBorderlessBounds();
                }
                catch
                {
                    RestoreDecorationHints();
                    throw;
                }

                return;
            }

            if (mode == WindowMode.Fullscreen)
                CaptureDecorationHints();

            RestoreDecorationHints();
            silkPlatform.ApplyMode(mode, windowedState, resizable);

            if (mode == WindowMode.Windowed)
            {
                originalHints = null;
                decorationStateCaptured = false;
                borderlessMonitor = null;
            }
        }

        public bool RefreshBorderlessBounds()
        {
            if (!decorationStateCaptured)
                return false;

            return SetBorderlessBounds();
        }

        public bool TryCenter()
        {
            if (!silkPlatform.TryCenter())
                return false;

            SetBounds(
                window.Position.X,
                window.Position.Y,
                window.Size.X,
                window.Size.Y);
            return true;
        }

        private void CaptureDecorationHints()
        {
            if (decorationStateCaptured)
                return;

            (nint display, nuint windowId) = GetX11Window();
            nint motifHintsAtom = XInternAtom(display, "_MOTIF_WM_HINTS", false);

            int status = XGetWindowProperty(
                display,
                windowId,
                motifHintsAtom,
                0,
                5,
                false,
                0,
                out _,
                out int format,
                out nuint itemCount,
                out _,
                out nint data);

            try
            {
                if (status == 0 && format == 32 && itemCount >= 5 && data != 0)
                {
                    originalHints = ReadHints(data);
                }

                decorationStateCaptured = true;
            }
            finally
            {
                if (data != 0)
                    XFree(data);
            }
        }

        private void SetDecorations(bool enabled)
        {
            (nint display, nuint windowId) = GetX11Window();
            nint motifHintsAtom = XInternAtom(display, "_MOTIF_WM_HINTS", false);

            if (!enabled)
            {
                var hints = new MotifWmHints
                {
                    Flags = MwmHintsDecorations,
                    Decorations = 0
                };

                if (XChangeProperty(
                        display,
                        windowId,
                        motifHintsAtom,
                        motifHintsAtom,
                        32,
                        PropModeReplace,
                        ref hints,
                        5) == 0)
                {
                    throw new InvalidOperationException("X11 rejected the decoration hint update.");
                }
            }
            else
            {
                XDeleteProperty(display, windowId, motifHintsAtom);
            }

            XFlush(display);
        }

        private void RestoreDecorationHints()
        {
            if (!decorationStateCaptured)
                return;

            (nint display, nuint windowId) = GetX11Window();
            nint motifHintsAtom = XInternAtom(display, "_MOTIF_WM_HINTS", false);

            if (originalHints is { } hints)
            {
                XChangeProperty(
                    display,
                    windowId,
                    motifHintsAtom,
                    motifHintsAtom,
                    32,
                    PropModeReplace,
                    ref hints,
                    5);
            }
            else
            {
                XDeleteProperty(display, windowId, motifHintsAtom);
            }

            XFlush(display);
        }

        private bool SetBorderlessBounds()
        {
            if (window.Monitor is not { } monitor)
                throw new InvalidOperationException(
                    "Cannot apply X11 borderless mode because no monitor is associated with the window.");

            var origin = monitor.Bounds.Origin;
            var size = monitor.Bounds.Size;
            var currentMonitor = new WindowPlatformMonitor(
                origin.ToAbstraction(),
                size.ToAbstraction());

            if (borderlessMonitor == currentMonitor
                && window.Position.X == origin.X
                && window.Position.Y == origin.Y
                && window.Size.X == size.X
                && window.Size.Y == size.Y)
                return false;

            SetBounds(origin.X, origin.Y, size.X, size.Y);
            borderlessMonitor = currentMonitor;
            return true;
        }

        private void SetBounds(int x, int y, int width, int height)
        {
            (nint display, nuint windowId) = GetX11Window();
            if (XMoveResizeWindow(
                    display,
                    windowId,
                    x,
                    y,
                    checked((uint)Math.Max(0, width)),
                    checked((uint)Math.Max(0, height))) == 0)
            {
                throw new InvalidOperationException("X11 rejected the window bounds update.");
            }

            XFlush(display);
        }

        private (nint Display, nuint Window) GetX11Window()
        {
            INativeWindowHandle handle = silkPlatform.GetNativeHandle();
            if (handle.Display is not { } display || handle.XWindow is not { } windowId)
                throw new PlatformNotSupportedException("The window does not expose an X11 handle.");

            return (display, unchecked((nuint)windowId.ToInt64()));
        }

        private static MotifWmHints ReadHints(nint data)
        {
            int stride = IntPtr.Size;
            uint Read(int index)
                => stride == 8
                    ? unchecked((uint)Marshal.ReadInt64(data, index * stride))
                    : unchecked((uint)Marshal.ReadInt32(data, index * stride));

            return new MotifWmHints
            {
                Flags = Read(0),
                Functions = Read(1),
                Decorations = Read(2),
                InputMode = Read(3),
                Status = Read(4)
            };
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MotifWmHints
        {
            public ulong Flags;
            public ulong Functions;
            public ulong Decorations;
            public ulong InputMode;
            public ulong Status;
        }

        [DllImport("libX11.so.6", CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
        private static extern nint XInternAtom(nint display, string atomName, bool onlyIfExists);

        [DllImport("libX11.so.6", CallingConvention = CallingConvention.Cdecl)]
        private static extern int XGetWindowProperty(
            nint display,
            nuint window,
            nint property,
            nint longOffset,
            nint longLength,
            bool delete,
            nint requestedType,
            out nint actualType,
            out int actualFormat,
            out nuint itemCount,
            out nuint bytesAfter,
            out nint prop);

        [DllImport("libX11.so.6", CallingConvention = CallingConvention.Cdecl)]
        private static extern int XChangeProperty(
            nint display,
            nuint window,
            nint property,
            nint type,
            int format,
            int mode,
            ref MotifWmHints data,
            int elementCount);

        [DllImport("libX11.so.6", CallingConvention = CallingConvention.Cdecl)]
        private static extern int XDeleteProperty(nint display, nuint window, nint property);

        [DllImport("libX11.so.6", CallingConvention = CallingConvention.Cdecl)]
        private static extern int XMoveResizeWindow(
            nint display,
            nuint window,
            int x,
            int y,
            uint width,
            uint height);

        [DllImport("libX11.so.6", CallingConvention = CallingConvention.Cdecl)]
        private static extern int XFlush(nint display);

        [DllImport("libX11.so.6", CallingConvention = CallingConvention.Cdecl)]
        private static extern int XFree(nint data);
    }
}
