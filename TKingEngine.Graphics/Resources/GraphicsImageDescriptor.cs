namespace TKingEngine.Graphics.Resources
{
    internal sealed record class GraphicsImageDescriptor(
        uint Width,
        uint Height,
        GraphicsImageFormat Format,
        uint MipLevels)
    {
        public bool IsValid => Width > 0 && Height > 0 && MipLevels > 0;
    }
}
