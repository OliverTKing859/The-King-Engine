using Silk.NET.Windowing;
using TKingEngine.Infrastructure.Window.Integration.OS.Linux;

namespace TKingEngine.Infrastructure.Window.Integration.OS.Linux.Wayland
{
    /// <summary>Wayland capability adapter retaining the Linux platform boundary.</summary>
    internal sealed class LinuxWaylandWindowPlatform : LinuxWindowPlatform
    {
        public LinuxWaylandWindowPlatform(IWindow window) : base(window) { }
    }
}
