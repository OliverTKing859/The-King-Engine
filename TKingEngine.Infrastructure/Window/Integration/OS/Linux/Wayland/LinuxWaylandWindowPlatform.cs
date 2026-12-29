using Silk.NET.Windowing;

namespace TKingEngine.Infrastructure.Window.Integration.OS.Linux.Wayland
{
    /// <summary>Wayland capability adapter retaining the Linux platform boundary.</summary>
    internal sealed class LinuxWaylandWindowPlatform : LinuxWindowPlatform
    {
        public LinuxWaylandWindowPlatform(IWindow window) : base(window)
        {
        }
    }
}
