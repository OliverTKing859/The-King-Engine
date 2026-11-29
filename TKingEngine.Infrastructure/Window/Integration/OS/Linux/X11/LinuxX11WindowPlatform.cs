using Silk.NET.Windowing;
using TKingEngine.Infrastructure.Window.Integration.OS.Linux;

namespace TKingEngine.Infrastructure.Window.Integration.OS.Linux.X11
{
    /// <summary>X11 capability adapter retaining the Linux platform boundary.</summary>
    internal sealed class LinuxX11WindowPlatform : LinuxWindowPlatform
    {
        public LinuxX11WindowPlatform(IWindow window) : base(window) { }
    }
}
