using TKingEngine.API.Module.Texture;

namespace TKingEngine.Graphics.Resources
{
    internal sealed record class GraphicsSamplerDescriptor(TextureFilter Filter)
    {
        public static GraphicsSamplerDescriptor Linear { get; } = new(TextureFilter.Linear);
    }
}
