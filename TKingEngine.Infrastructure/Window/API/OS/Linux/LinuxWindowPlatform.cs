using Silk.NET.Windowing;
using TKingEngine.Infrastructure.Window.API.SilkNet.Platform;

namespace TKingEngine.Infrastructure.Window.API.OS.Linux
{
    /// <summary>Linux platform adapter for neutral native window capabilities.</summary>
    internal class LinuxWindowPlatform : SilkNetWindowPlatform
    {
        public LinuxWindowPlatform(IWindow window) : base(window) { }
    }
}
