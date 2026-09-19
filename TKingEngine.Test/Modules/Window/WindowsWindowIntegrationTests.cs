using System.Runtime.InteropServices;

using TKingEngine.API.Module.Window;
using TKingEngine.Graphics.API.SilkNet.Vulkan.Settings;
using TKingEngine.Infrastructure.Logger.Console;
using TKingEngine.Infrastructure.Window.API.SilkNet.Devices;
using TKingEngine.Internal.Graphics.Config;
using TKingEngine.Internal.Window.Config;

using Xunit;
using Xunit.Sdk;

namespace TKingEngine.Test.Modules.Window;

public sealed class WindowsWindowIntegrationTests
{
    [Fact]
    public void NativeBorderlessWindowedAndBorderlessFullscreenKeepTheSameHwnd()
    {
        RequireWindows();

        using var window = CreateWindow();
        nint? initialHwnd = null;
        int desktopWidth = 0;
        int desktopHeight = 0;
        nint initialStyle = 0;
        nint initialExtendedStyle = 0;
        Rect initialRect = default;
        Exception? failure = null;

        window.Loaded += () =>
        {
            try
            {
                initialHwnd = window.GetNativeHandle().Hwnd;
                Assert.NotNull(initialHwnd);
                desktopWidth = GetSystemMetrics(SmCxScreen);
                desktopHeight = GetSystemMetrics(SmCyScreen);
                initialStyle = GetWindowLongPtr(initialHwnd.Value, GwlStyle);
                initialExtendedStyle = GetWindowLongPtr(initialHwnd.Value, GwlExStyle);
                initialRect = GetWindowRect(initialHwnd.Value);

                Assert.NotEqual(0, initialStyle.ToInt64() & DecorationStyleMask);

                window.SetMode(WindowMode.BorderlessWindowed);
                Assert.Equal(initialHwnd, window.GetNativeHandle().Hwnd);
                Assert.Equal(0, GetWindowLongPtr(initialHwnd.Value, GwlStyle).ToInt64() & DecorationStyleMask);
                Assert.Equal(0, GetWindowLongPtr(initialHwnd.Value, GwlExStyle).ToInt64() & WsExTopmost);
                Assert.Equal(640, window.Size.X);
                Assert.Equal(360, window.Size.Y);

                window.SetMode(WindowMode.BorderlessFullscreen);
                Assert.Equal(initialHwnd, window.GetNativeHandle().Hwnd);
                Assert.Equal(0, GetWindowLongPtr(initialHwnd.Value, GwlStyle).ToInt64() & DecorationStyleMask);
                Assert.Equal(0, GetWindowLongPtr(initialHwnd.Value, GwlExStyle).ToInt64() & WsExTopmost);
                Assert.Equal(GetMonitorRect(initialHwnd.Value), GetWindowRect(initialHwnd.Value));

                window.SetMode(WindowMode.Windowed);
                Assert.Equal(initialHwnd, window.GetNativeHandle().Hwnd);
                Assert.Equal(initialStyle, GetWindowLongPtr(initialHwnd.Value, GwlStyle));
                Assert.Equal(initialExtendedStyle, GetWindowLongPtr(initialHwnd.Value, GwlExStyle));
                Assert.Equal(initialRect, GetWindowRect(initialHwnd.Value));
                Assert.Equal(desktopWidth, GetSystemMetrics(SmCxScreen));
                Assert.Equal(desktopHeight, GetSystemMetrics(SmCyScreen));
            }
            catch (Exception exception)
            {
                failure = exception;
            }
            finally
            {
                window.Close();
            }
        };

        window.Run();
        Assert.Null(failure);
    }

    [Fact]
    public void TwoNativeWindowsKeepIndependentHandles()
    {
        RequireWindows();

        using var first = CreateWindow(new WindowId(101));
        using var second = CreateWindow(new WindowId(102));
        nint? firstHwnd = null;
        nint? secondHwnd = null;
        Exception? failure = null;

        second.Loaded += () =>
        {
            secondHwnd = second.GetNativeHandle().Hwnd;
            second.Close();
        };

        first.Loaded += () =>
        {
            try
            {
                firstHwnd = first.GetNativeHandle().Hwnd;
                second.Run();
                first.SetMode(WindowMode.BorderlessFullscreen);
            }
            catch (Exception exception)
            {
                failure = exception;
            }
            finally
            {
                first.Close();
            }
        };

        first.Run();

        Assert.Null(failure);
        Assert.NotNull(firstHwnd);
        Assert.NotNull(secondHwnd);
        Assert.NotEqual(firstHwnd, secondHwnd);
        Assert.Equal(WindowMode.BorderlessFullscreen, first.Mode);
        Assert.Equal(WindowMode.Windowed, second.Mode);
    }

    [Fact]
    public void NativeFullscreenRestoresWindowedModeAndHandle()
    {
        RequireWindows();

        using var window = CreateWindow(new WindowId(103));
        nint? hwnd = null;
        int desktopWidth = 0;
        int desktopHeight = 0;
        Exception? failure = null;

        window.Loaded += () =>
        {
            try
            {
                hwnd = window.GetNativeHandle().Hwnd;
                desktopWidth = GetSystemMetrics(SmCxScreen);
                desktopHeight = GetSystemMetrics(SmCyScreen);
                window.SetMode(WindowMode.Fullscreen);
                Assert.Equal(hwnd, window.GetNativeHandle().Hwnd);
                Assert.Equal(WindowMode.Fullscreen, window.Mode);

                window.SetMode(WindowMode.Windowed);
                Assert.Equal(hwnd, window.GetNativeHandle().Hwnd);
                Assert.Equal(WindowMode.Windowed, window.Mode);
                Assert.Equal(desktopWidth, GetSystemMetrics(SmCxScreen));
                Assert.Equal(desktopHeight, GetSystemMetrics(SmCyScreen));
            }
            catch (Exception exception)
            {
                failure = exception;
            }
            finally
            {
                window.Close();
            }
        };

        window.Run();
        Assert.Null(failure);
    }

    [Fact]
    public void BorderlessFullscreenAndFullscreenRemainDistinctModes()
    {
        RequireWindows();

        using var window = CreateWindow(new WindowId(106));
        nint? hwnd = null;
        Exception? failure = null;

        window.Loaded += () =>
        {
            try
            {
                hwnd = window.GetNativeHandle().Hwnd;

                window.SetMode(WindowMode.BorderlessFullscreen);
                Assert.Equal(WindowMode.BorderlessFullscreen, window.Mode);
                Assert.Equal(hwnd, window.GetNativeHandle().Hwnd);

                window.SetMode(WindowMode.Fullscreen);
                Assert.Equal(WindowMode.Fullscreen, window.Mode);
                Assert.Equal(hwnd, window.GetNativeHandle().Hwnd);

                window.SetMode(WindowMode.BorderlessFullscreen);
                Assert.Equal(WindowMode.BorderlessFullscreen, window.Mode);
                Assert.Equal(hwnd, window.GetNativeHandle().Hwnd);

                window.SetMode(WindowMode.Windowed);
                Assert.Equal(WindowMode.Windowed, window.Mode);

                for (int cycle = 0; cycle < 3; cycle++)
                {
                    window.SetMode(WindowMode.Fullscreen);
                    Assert.Equal(WindowMode.Fullscreen, window.Mode);
                window.SetMode(WindowMode.Windowed);
                Assert.Equal(WindowMode.Windowed, window.Mode);

                window.SetMode(WindowMode.Fullscreen);
                Assert.Equal(WindowMode.Fullscreen, window.Mode);
                window.SetMode(WindowMode.BorderlessWindowed);
                Assert.Equal(WindowMode.BorderlessWindowed, window.Mode);
                window.SetMode(WindowMode.Windowed);
                Assert.Equal(WindowMode.Windowed, window.Mode);

                window.SetMode(WindowMode.BorderlessFullscreen);
                Assert.Equal(WindowMode.BorderlessFullscreen, window.Mode);
                window.SetMode(WindowMode.Fullscreen);
                Assert.Equal(WindowMode.Fullscreen, window.Mode);
                window.SetMode(WindowMode.Windowed);
                Assert.Equal(WindowMode.Windowed, window.Mode);
            }
            }
            catch (Exception exception)
            {
                failure = exception;
            }
            finally
            {
                window.Close();
            }
        };

        window.Run();
        Assert.Null(failure);
    }

    [Fact]
    public void ExclusiveFullscreenIsNotReportedAsSupportedByCurrentBackend()
    {
        RequireWindows();

        using var window = CreateWindow(new WindowId(105));
        Exception? failure = null;

        window.Loaded += () =>
        {
            try
            {
                Assert.Throws<NotSupportedException>(
                    () => window.SetMode(WindowMode.ExclusiveFullscreen));
                Assert.Equal(WindowMode.Windowed, window.Mode);
            }
            catch (Exception exception)
            {
                failure = exception;
            }
            finally
            {
                window.Close();
            }
        };

        window.Run();
        Assert.Null(failure);
    }

    [Fact]
    public void BorderlessFullscreenFollowsTheSecondPhysicalMonitor()
    {
        RequireWindows();

        MonitorSnapshot[] monitors = EnumerateMonitors();
        if (monitors.Length < 2)
            throw SkipException.ForSkip("The test requires at least two physical Windows monitors.");

        MonitorSnapshot firstMonitor = monitors[0];
        MonitorSnapshot secondMonitor = monitors[1];
        using var window = CreateWindow(new WindowId(104));
        nint? hwnd = null;
        Exception? failure = null;
        int framesAfterMove = 0;
        uint firstDpi = 0;
        uint secondDpi = 0;
        bool moved = false;
        bool validated = false;

        window.Loaded += () =>
        {
            try
            {
                hwnd = window.GetNativeHandle().Hwnd;
                Assert.NotNull(hwnd);

                SetNativePosition(
                    hwnd.Value,
                    firstMonitor.Monitor.Left + 100,
                    firstMonitor.Monitor.Top + 100,
                    640,
                    360);
                window.SetMode(WindowMode.BorderlessFullscreen);
                Assert.Equal(firstMonitor.Monitor, GetWindowRect(hwnd.Value));
                firstDpi = GetDpiForWindow(hwnd.Value);

                SetNativePosition(
                    hwnd.Value,
                    secondMonitor.Monitor.Left + 100,
                    secondMonitor.Monitor.Top + 100,
                    640,
                    360);
                moved = true;
            }
            catch (Exception exception)
            {
                failure = exception;
                window.Close();
            }
        };

        window.Updated += _ =>
        {
            if (!moved || validated || failure is not null)
                return;

            framesAfterMove++;
            if (MonitorFromWindow(hwnd!.Value, MonitorDefaultToNearest) == secondMonitor.Handle
                && GetWindowRect(hwnd.Value).Equals(secondMonitor.Monitor))
            {
                secondDpi = GetDpiForWindow(hwnd.Value);
                validated = true;
                window.Close();
            }
            else if (framesAfterMove > 120)
            {
                failure = new Xunit.Sdk.XunitException(
                    "BorderlessFullscreen did not follow the second monitor within the allotted frames.");
                window.Close();
            }
        };

        window.Run();

        Assert.Null(failure);
        Assert.True(validated);
        if (firstDpi != 0 && secondDpi != 0)
            Assert.True(firstDpi > 0 && secondDpi > 0);
    }

    private static SilkNetWindowDevice CreateWindow(WindowId id = default)
        => new(
            id == default ? new WindowId(100) : id,
            new WindowConfig
            {
                Title = "TKE Native Window Test",
                Width = 640,
                Height = 360,
                Resizable = true,
                Mode = WindowMode.Windowed
            },
            new GraphicsConfig { VSync = false },
            new VulkanSettings(),
            new ConsoleLogger());

    private static void RequireWindows()
    {
        if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            throw SkipException.ForSkip("Native Windows integration tests require Windows.");
    }

    private static MonitorSnapshot[] EnumerateMonitors()
    {
        var monitors = new List<MonitorSnapshot>();
        MonitorEnumProc callback = (nint handle, nint hdc, ref Rect clip, nint data) =>
        {
            var info = new MonitorInfo
            {
                Size = (uint)Marshal.SizeOf<MonitorInfo>()
            };
            if (GetMonitorInfoW(handle, ref info))
                monitors.Add(new MonitorSnapshot(handle, info.Monitor, info.Work, (info.Flags & 1) != 0));
            return true;
        };

        Assert.True(EnumDisplayMonitors(nint.Zero, nint.Zero, callback, nint.Zero));
        return monitors.ToArray();
    }

    private static void SetNativePosition(nint hwnd, int x, int y, int width, int height)
    {
        Assert.True(SetWindowPos(
            hwnd,
            nint.Zero,
            x,
            y,
            width,
            height,
            SwpNoActivate | SwpNoZOrder | SwpShowWindow));
    }

    private const int GwlStyle = -16;
    private const int GwlExStyle = -20;
    private const long WsCaption = 0x00C00000L;
    private const long WsThickFrame = 0x00040000L;
    private const long WsExTopmost = 0x00000008L;
    private const uint MonitorDefaultToNearest = 2;
    private const int SmCxScreen = 0;
    private const int SmCyScreen = 1;
    private const uint SwpNoActivate = 0x0010;
    private const uint SwpNoZOrder = 0x0004;
    private const uint SwpShowWindow = 0x0040;
    private const long DecorationStyleMask = WsCaption | WsThickFrame;

    private static nint GetWindowLongPtr(nint hwnd, int index)
        => GetWindowLongPtrW(hwnd, index);

    private static Rect GetWindowRect(nint hwnd)
    {
        Assert.True(GetWindowRectNative(hwnd, out Rect rect));
        return rect;
    }

    private static Rect GetMonitorRect(nint hwnd)
    {
        nint monitor = MonitorFromWindow(hwnd, MonitorDefaultToNearest);
        Assert.NotEqual(nint.Zero, monitor);

        var info = new MonitorInfo
        {
            Size = (uint)Marshal.SizeOf<MonitorInfo>()
        };
        Assert.True(GetMonitorInfoW(monitor, ref info));
        return info.Monitor;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect : IEquatable<Rect>
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;

        public bool Equals(Rect other)
            => Left == other.Left
            && Top == other.Top
            && Right == other.Right
            && Bottom == other.Bottom;

        public override bool Equals(object? obj)
            => obj is Rect other && Equals(other);

        public override int GetHashCode()
            => HashCode.Combine(Left, Top, Right, Bottom);

        public override string ToString()
            => $"{Left},{Top}-{Right},{Bottom}";
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo
    {
        public uint Size;
        public Rect Monitor;
        public Rect Work;
        public uint Flags;
    }

    private sealed record MonitorSnapshot(
        nint Handle,
        Rect Monitor,
        Rect Work,
        bool IsPrimary);

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate bool MonitorEnumProc(
        nint hMonitor,
        nint hdcMonitor,
        ref Rect lprcMonitor,
        nint dwData);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW", SetLastError = true)]
    private static extern nint GetWindowLongPtrW(nint hWnd, int nIndex);

    [DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int nIndex);

    [DllImport("user32.dll", EntryPoint = "GetWindowRect", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetWindowRectNative(nint hWnd, out Rect lpRect);

    [DllImport("user32.dll", EntryPoint = "MonitorFromWindow", SetLastError = true)]
    private static extern nint MonitorFromWindow(nint hWnd, uint dwFlags);

    [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfoW(nint hMonitor, ref MonitorInfo lpmi);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint GetDpiForWindow(nint hWnd);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumDisplayMonitors(
        nint hdc,
        nint clip,
        MonitorEnumProc callback,
        nint data);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(
        nint hWnd,
        nint hWndInsertAfter,
        int x,
        int y,
        int width,
        int height,
        uint flags);

}
