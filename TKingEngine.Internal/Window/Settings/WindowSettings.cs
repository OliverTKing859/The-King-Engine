namespace TKingEngine.Internal.Window.Settings
{
    using TKingEngine.API.Module.Window;
    /// <summary>Mutable desired properties of a running window.</summary>
    internal sealed class WindowSettings
    {
        public string Title { get; set; } = "TKing Engine";
        public int Width { get; set; } = 1280;
        public int Height { get; set; } = 720;
        public bool Resizable { get; set; } = true;
        public WindowMode Mode { get; set; } = WindowMode.Windowed;
    }
}
