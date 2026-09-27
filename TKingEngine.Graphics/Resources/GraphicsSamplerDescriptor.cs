using TKingEngine.API.Module.Texture;

namespace TKingEngine.Graphics.Resources
{
    internal sealed record class GraphicsSamplerDescriptor(TextureFilter Filter)
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public static GraphicsSamplerDescriptor Linear { get; } = new(TextureFilter.Linear);
    }
}
