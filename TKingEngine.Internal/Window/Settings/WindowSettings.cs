namespace TKingEngine.Internal.Window.Settings
{
    /// <summary>Mutable desired properties of a running window.</summary>
    internal sealed class WindowSettings
    {
        public string Title { get; set; } = "TKing Engine";
        public int Width { get; set; } = 1280;
        public int Height { get; set; } = 720;
        public bool Resizable { get; set; } = true;
        public bool Fullscreen { get; set; }
        public bool Borderless { get; set; }
    }
}
