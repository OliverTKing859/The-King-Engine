using System;
using System.Runtime.InteropServices;
using Silk.NET.Windowing;

using TKingEngine.Internal.Window.Platform;

namespace TKingEngine.Infrastructure.Window.Platform
{
    /// <summary>Creates the platform adapter for one concrete Silk.NET window.</summary>
    internal static class WindowPlatformFactory
    {
        public static TKingEngine.Internal.Window.Platform.IWindowPlatform Create(IWindow window)
        {
            ArgumentNullException.ThrowIfNull(window);

            return RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
                ? new Windows.WindowsWindowPlatform(window)
                : RuntimeInformation.IsOSPlatform(OSPlatform.Linux)
                    ? new Linux.LinuxWindowPlatform(window)
                : new API.SilkNet.SilkNetWindowPlatform(window);
        }
    }
}
