using System;
using System.ComponentModel;
using System.Runtime.InteropServices;

using Silk.NET.Windowing;

using TKingEngine.API.Module.Window;
using TKingEngine.Infrastructure.Window.API.SilkNet;
using TKingEngine.Infrastructure.Window.API.SilkNet.Helpers;
using TKingEngine.Internal.Window.Context.Handle;
using TKingEngine.Internal.Window.Platform;

namespace TKingEngine.Infrastructure.Window.Platform.Windows
{
    /// <summary>
    /// Applies Windows-specific native window operations for one concrete TKE window.
    /// </summary>
    /// <remarks>
    /// BorderlessFullscreen changes only the native caption and resize-frame style. Extended
    /// styles are captured and restored but are not modified by this operation.
    /// </remarks>
    internal sealed class WindowsWindowPlatform : TKingEngine.Internal.Window.Platform.IWindowPlatform
    {
        private const int GwlStyle = -16;
        private const int GwlExStyle = -20;

        private const long WsCaption = 0x00C00000L;
        private const long WsThickFrame = 0x00040000L;

        private const uint SwpNoActivate = 0x0010;
        private const uint SwpNoZOrder = 0x0004;
        private const uint SwpNoSize = 0x0001;
        private const uint SwpNoMove = 0x0002;
        private const uint SwpFrameChanged = 0x0020;
        private const uint SwpShowWindow = 0x0040;
        private const uint MonitorDefaultToNearest = 2;

        private readonly Silk.NET.Windowing.IWindow window;
        private readonly SilkNetWindowPlatform silkPlatform;
        private NativeWindowedState? nativeWindowedState;
        private WindowPlatformMonitor? borderlessMonitor;

        public WindowsWindowPlatform(Silk.NET.Windowing.IWindow window)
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
            if (mode == WindowMode.Windowed)
            {
                LeaveFullscreenIfActive();
                RestoreNativeStylesIfNecessary();
                silkPlatform.ApplyMode(mode, windowedState, resizable);

                nativeWindowedState = null;
                borderlessMonitor = null;

                return;
            }

            if (mode == WindowMode.BorderlessFullscreen)
            {
                LeaveFullscreenIfActive();
                ApplyBorderless(windowedState, resizable);
                return;
            }

            if (mode == WindowMode.BorderlessWindowed)
            {
                LeaveFullscreenIfActive();
                CaptureNativeStylesIfNecessary();
            }

            if (mode == WindowMode.Fullscreen)
            {
                PrepareSilkFullscreenTransition(windowedState, resizable);
                CaptureNativeStylesIfNecessary();
            }

            RestoreNativeStylesIfNecessary();
            silkPlatform.ApplyMode(mode, windowedState, resizable);

            if (mode == WindowMode.Fullscreen
                && window.WindowState != Silk.NET.Windowing.WindowState.Fullscreen)
            {
                throw new InvalidOperationException(
                    "Silk.NET did not enter WindowState.Fullscreen during the window mode transition.");
            }

        }

        public bool RefreshBorderlessBounds()
        {
            if (nativeWindowedState is null)
                return false;

            return SetBorderlessBounds();
        }

        public bool TryCenter()
            => silkPlatform.TryCenter();

        private void ApplyBorderless(
            WindowedWindowState windowedState,
            bool resizable)
        {
            CaptureNativeStylesIfNecessary();

            try
            {
                SetBorderlessStyles();
                silkPlatform.ApplyMode(WindowMode.BorderlessFullscreen, windowedState, resizable);
                SetBorderlessBounds();
            }
            catch
            {
                RestoreNativeStylesIfNecessary();
                throw;
            }
        }

        private void LeaveFullscreenIfActive()
        {
            if (window.WindowState != Silk.NET.Windowing.WindowState.Fullscreen)
                return;

            // Let GLFW complete its fullscreen detach before TKE changes
            // styles or applies logical windowed geometry.
            silkPlatform.LeaveFullscreen();
        }

        private void PrepareSilkFullscreenTransition(
            WindowedWindowState windowedState,
            bool resizable)
        {
            if (nativeWindowedState is null
                || window.WindowState == Silk.NET.Windowing.WindowState.Fullscreen)
                return;

            // GLFW captures its non-fullscreen position and size when it
            // enters fullscreen. BorderlessFullscreen currently has monitor
            // geometry, so restore the logical windowed geometry first or GLFW
            // would remember the monitor bounds as the windowed state.
            silkPlatform.ApplyMode(WindowMode.Windowed, windowedState, resizable);
            RestoreNativeStylesIfNecessary();
            borderlessMonitor = null;
        }

        private void CaptureNativeStylesIfNecessary()
        {
            if (nativeWindowedState is not null)
                return;

            nint hwnd = GetHwnd();
            nativeWindowedState = new NativeWindowedState(
                GetWindowLongPtr(hwnd, GwlStyle),
                GetWindowLongPtr(hwnd, GwlExStyle));
        }

        private void SetBorderlessStyles()
        {
            nint hwnd = GetHwnd();
            nint style = GetWindowLongPtr(hwnd, GwlStyle);
            long borderlessStyle = style.ToInt64() & ~(WsCaption | WsThickFrame);

            SetWindowLongPtr(hwnd, GwlStyle, new nint(borderlessStyle));
            // The extended style is intentionally left unchanged.
            SetBounds(
                window.Position.X,
                window.Position.Y,
                window.Size.X,
                window.Size.Y,
                SwpNoActivate | SwpFrameChanged);
        }

        private void RestoreNativeStylesIfNecessary()
        {
            if (nativeWindowedState is not { } saved)
                return;

            nint hwnd = GetHwnd();
            SetWindowLongPtr(hwnd, GwlStyle, saved.Style);
            SetWindowLongPtr(hwnd, GwlExStyle, saved.ExtendedStyle);
            SetWindowPos(
                hwnd,
                nint.Zero,
                0,
                0,
                0,
                0,
                SwpNoActivate | SwpNoZOrder | SwpNoMove | SwpNoSize | SwpFrameChanged);
        }

        private bool SetBorderlessBounds()
        {
            (var origin, var size) = GetNativeMonitorBounds();
            var currentMonitor = new WindowPlatformMonitor(
                origin.ToAbstraction(),
                size.ToAbstraction());

            if (borderlessMonitor == currentMonitor
                && window.Position == origin
                && window.Size == size)
                return false;

            SetBounds(
                origin.X,
                origin.Y,
                size.X,
                size.Y,
                SwpNoActivate | SwpFrameChanged | SwpShowWindow);
            borderlessMonitor = currentMonitor;
            return true;
        }

        private nint GetHwnd()
        {
            nint? hwnd = silkPlatform.GetNativeHandle().Hwnd;
            if (hwnd is null or 0)
                throw new InvalidOperationException(
                    "The Silk.NET window does not expose a Win32 HWND.");

            return hwnd.Value;
        }

        private (Silk.NET.Maths.Vector2D<int> Origin, Silk.NET.Maths.Vector2D<int> Size)
            GetNativeMonitorBounds()
        {
            nint monitor = MonitorFromWindow(GetHwnd(), MonitorDefaultToNearest);
            if (monitor == nint.Zero)
                throw new InvalidOperationException(
                    "Cannot apply Windows borderless mode because no monitor is associated with the window.");

            var info = new MonitorInfo
            {
                Size = (uint)Marshal.SizeOf<MonitorInfo>()
            };
            if (!GetMonitorInfoW(monitor, ref info))
                ThrowLastWin32Error(nameof(GetMonitorInfoW));

            return (
                new Silk.NET.Maths.Vector2D<int>(info.Monitor.Left, info.Monitor.Top),
                new Silk.NET.Maths.Vector2D<int>(
                    info.Monitor.Right - info.Monitor.Left,
                    info.Monitor.Bottom - info.Monitor.Top));
        }

        private void SetBounds(int x, int y, int width, int height, uint flags)
        {
            if (!SetWindowPos(GetHwnd(), nint.Zero, x, y, width, height, flags))
                ThrowLastWin32Error(nameof(SetWindowPos));
        }

        private static nint GetWindowLongPtr(nint hwnd, int index)
        {
            Marshal.SetLastPInvokeError(0);
            nint value = GetWindowLongPtrW(hwnd, index);
            if (value == 0 && Marshal.GetLastPInvokeError() != 0)
                ThrowLastWin32Error(nameof(GetWindowLongPtrW));

            return value;
        }

        private static void SetWindowLongPtr(nint hwnd, int index, nint value)
        {
            Marshal.SetLastPInvokeError(0);
            nint previous = SetWindowLongPtrW(hwnd, index, value);
            if (previous == 0 && Marshal.GetLastPInvokeError() != 0)
                ThrowLastWin32Error(nameof(SetWindowLongPtrW));
        }

        private static void ThrowLastWin32Error(string operation)
            => throw new Win32Exception(Marshal.GetLastPInvokeError(), operation);

        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW", SetLastError = true)]
        private static extern nint GetWindowLongPtrW(nint hWnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW", SetLastError = true)]
        private static extern nint SetWindowLongPtrW(nint hWnd, int nIndex, nint dwNewLong);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetWindowPos(
            nint hWnd,
            nint hWndInsertAfter,
            int X,
            int Y,
            int cx,
            int cy,
            uint uFlags);

        [DllImport("user32.dll", EntryPoint = "GetWindowRect", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetWindowRect(nint hWnd, out Rect lpRect);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern nint MonitorFromWindow(nint hWnd, uint dwFlags);

        [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetMonitorInfoW(nint hMonitor, ref MonitorInfo lpmi);

        [StructLayout(LayoutKind.Sequential)]
        private struct Rect
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MonitorInfo
        {
            public uint Size;
            public Rect Monitor;
            public Rect Work;
            public uint Flags;
        }

        private sealed record NativeWindowedState(
            nint Style,
            nint ExtendedStyle);
    }
}
