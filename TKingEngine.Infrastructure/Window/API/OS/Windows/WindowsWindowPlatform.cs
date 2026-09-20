using Silk.NET.Windowing;
using TKingEngine.Infrastructure.Window.API.SilkNet.Platform;

namespace TKingEngine.Infrastructure.Window.API.OS.Windows
{
    /// <summary>Windows platform adapter for neutral native window capabilities.</summary>
    internal sealed class WindowsWindowPlatform : SilkNetWindowPlatform
    {
        public WindowsWindowPlatform(IWindow window) : base(window) { }
    }
}
