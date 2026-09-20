using Silk.NET.Windowing;
using TKingEngine.Infrastructure.Window.Platform.Linux;

namespace TKingEngine.Infrastructure.Window.Platform.Linux.Wayland
{
    /// <summary>Wayland capability adapter retaining the Linux platform boundary.</summary>
    internal sealed class LinuxWaylandWindowPlatform : LinuxWindowPlatform
    {
        public LinuxWaylandWindowPlatform(IWindow window) : base(window) { }
    }
}
