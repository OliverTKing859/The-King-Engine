using System.Runtime.InteropServices;

using Silk.NET.Windowing;

using TKingEngine.Infrastructure.Window.Integration.SilkNet.Platform;

namespace TKingEngine.Infrastructure.Window.Integration.OS.Windows
{
    /// <summary>Win32 implementation of native Window style and monitor operations.</summary>
    internal sealed class WindowsWindowPlatform : SilkNetWindowPlatform
    {
        private const int  GwlStyle = -16;
        private const int  GwlExStyle = -20;
        private const long WsCaption = 0x00C00000L;
        private const long WsThickFrame = 0x00040000L;
        private const long WsMinimize = 0x00020000L;
        private const long WsMaximize = 0x00010000L;
        private const long WsSysMenu = 0x00080000L;
        private const uint SwpNoActivate = 0x0010;
        private const uint SwpNoZOrder = 0x0004;
        private const uint SwpNoSize = 0x0001;
        private const uint SwpNoMove = 0x0002;
        private const uint SwpFrameChanged = 0x0020;
        private const uint SwpShowWindow = 0x0040;
        private const uint MonitorDefaultToNearest = 2;

        private NativeStyles? _originalStyles;

        public WindowsWindowPlatform(IWindow window) : base(window)
        {
        }

        public override void SetDecorated(bool decorated)
        {
            nint hwnd = GetHwnd();

            if (!decorated)
            {
                CaptureStyles(hwnd);
                nint style = GetWindowLongPtr(hwnd, GwlStyle);
                long borderless = style.ToInt64()
                    & ~(WsCaption | WsThickFrame | WsMinimize | WsMaximize | WsSysMenu);
                SetWindowLongPtr(
                    hwnd,
                    GwlStyle,
                    new nint(borderless)
                    );
                SetWindowPos(hwnd, 0, 0, 0, 0, 0,
                    SwpNoActivate | SwpNoZOrder | SwpNoSize | SwpNoMove |
                    SwpFrameChanged | SwpShowWindow
                );

                return;
            }

            if (_originalStyles is not { } saved)
            {
                base.SetDecorated(true);

                return;
            }

            SetWindowLongPtr(
                hwnd,
                GwlStyle,
                saved.Style
                );
            SetWindowLongPtr(
                hwnd,
                GwlExStyle,
                saved.ExtendedStyle
                );
            SetWindowPos(hwnd, 0, 0, 0, 0, 0,
                SwpNoActivate | SwpNoZOrder | SwpNoSize | SwpNoMove |
                SwpFrameChanged | SwpShowWindow
            );
            _originalStyles = null;
        }

        public override void SetMonitorBounds()
        {
            nint hwnd = GetHwnd();
            nint monitor = MonitorFromWindow(hwnd, MonitorDefaultToNearest);
            if (monitor == 0)
                throw new InvalidOperationException(
                    "No monitor is associated with the native window."
                    );

            var info = new MonitorInfo { Size = (uint)Marshal.SizeOf<MonitorInfo>() };
            if (!GetMonitorInfoW(monitor, ref info))
                throw new InvalidOperationException(
                    "Could not query the associated monitor bounds."
                    );

            SetWindowPos(
                hwnd,
                0,
                info.Monitor.Left,
                info.Monitor.Top,
                info.Monitor.Right - info.Monitor.Left,
                info.Monitor.Bottom - info.Monitor.Top,
                SwpNoActivate | SwpNoZOrder | SwpFrameChanged | SwpShowWindow
                );
        }

        private nint GetHwnd()
        {
            nint? hwnd = GetNativeHandle().Hwnd;
            if (hwnd is null or 0)
                throw new InvalidOperationException(
                    "The Silk.NET window does not expose a Win32 HWND."
                    );

            return hwnd.Value;
        }

        private void CaptureStyles(nint hwnd)
        {
            if (_originalStyles is null)
                _originalStyles = new NativeStyles(
                    GetWindowLongPtr(hwnd, GwlStyle),
                    GetWindowLongPtr(hwnd, GwlExStyle)
                    );
        }

        private static nint GetWindowLongPtr(nint hwnd, int index)
            => GetWindowLongPtrW(hwnd, index);

        private static void SetWindowLongPtr(
            nint hwnd,
            int  index,
            nint value
            )
            => SetWindowLongPtrW(
                hwnd,
                index,
                value
                );

        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW", SetLastError = true)]
        private static extern nint GetWindowLongPtrW(nint hWnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW", SetLastError = true)]
        private static extern nint SetWindowLongPtrW(
            nint hWnd,
            int  nIndex,
            nint value
            );

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetWindowPos(
            nint hWnd,
            nint hWndInsertAfter,
            int  x,
            int  y,
            int  width,
            int  height,
            uint flags
            );

        [DllImport("user32.dll", SetLastError = true)]
        private static extern nint MonitorFromWindow(nint hWnd, uint flags);

        [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetMonitorInfoW(nint monitor, ref MonitorInfo info);

        private sealed record NativeStyles(nint Style, nint ExtendedStyle);
    }
}
