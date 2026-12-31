using System.Runtime.InteropServices;

namespace TKingEngine.Infrastructure.Window.Integration.OS.Windows
{
    /// <summary>
    ///     Win32 rectangle used by the monitor information marshaling.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct Rect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }
}