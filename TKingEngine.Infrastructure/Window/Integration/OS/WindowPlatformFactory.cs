using System;
using System.Runtime.InteropServices;

using Silk.NET.Windowing;

using TKingEngine.Infrastructure.Window.Integration.SilkNet.Platform;

namespace TKingEngine.Infrastructure.Window.Integration.OS
{
    /// <summary>Creates the platform adapter for one concrete Silk.NET window.</summary>
    internal static class WindowPlatformFactory
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PLATFORM ADAPTER CREATION
        // ════════════════════════════════════════════════════════════════════════════════
        public static Internal.Window.Platform.IWindowPlatform Create(IWindow window)
        {
            ArgumentNullException.ThrowIfNull(window);

            return RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
                ? new Windows.WindowsWindowPlatform(window)
                : RuntimeInformation.IsOSPlatform(OSPlatform.Linux)
                ? new Linux.LinuxWindowPlatform(window)
                : new SilkNetWindowPlatform(window);
        }
    }
}
