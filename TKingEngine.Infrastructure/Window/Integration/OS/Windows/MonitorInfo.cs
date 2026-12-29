using System.Runtime.InteropServices;

namespace TKingEngine.Infrastructure.Window.Integration.OS.Windows
{
    /// <summary>
    ///     Win32 monitor information structure for monitor bounds and work area.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct MonitorInfo
    {
        public uint Size;
        public Rect Monitor;
        public Rect Work;
        public uint Flags;
    }
}