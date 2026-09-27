namespace TKingEngine.Graphics.Resources
{
    internal sealed record class GraphicsImageDescriptor(
        uint                Width,
        uint                Height,
        GraphicsImageFormat Format,
        uint                MipLevels
        )
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public bool IsValid => Width > 0 && Height > 0 && MipLevels > 0;
    }
}
