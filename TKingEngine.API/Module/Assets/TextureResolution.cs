using TKingEngine.API.Module.Texture;

namespace TKingEngine.API.Module.Assets
{
    /// <summary>A texture resolution outcome, including the original request and any failure.</summary>
    public sealed record TextureResolution(ITexture Texture, string RequestedPath, bool IsFallback, string? Diagnostic);
}
