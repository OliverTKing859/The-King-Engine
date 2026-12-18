using TKingEngine.API.Module.Assets;
using TKingEngine.API.Module.Texture;
using TKingEngine.Graphics.Binding.Resource;
using TKingEngine.Internal.Assets;
using TKingEngine.Internal.Composition;
using TKingEngine.Internal.Texture.Data;

namespace TKingEngine.Modules.Texture.Contracts;

[ModuleServiceContract("Texture", "Composition")]
internal interface ITextureServices
{
    ITexture Texture { get; }
}

[ModuleServiceContract("Texture", "Renderer", "Composition")]
internal interface ITextureRenderDataProvider
{
    TextureRenderData CaptureRenderData(ITexture texture);
    GraphicsResourceSet? CreateResourceSet(IReadOnlyDictionary<string, TextureRenderData> textures);
}

[ModuleServiceContract("Texture", "Assets")]
internal interface ITextureAssetServices
{
    TextureImageData LoadImage(string path, IAssetLoader loader);
    ITexture CreateTexture(string name, TextureImageData image);
    ITexture CreateFallbackTexture();
    TextureSamplerCapabilities GetSamplerCapabilities();
    ITextureSamplerPreparationState PrepareSamplers(IReadOnlyCollection<TextureSamplerSettings> profiles);
}

/// <summary>Tracks completion of a texture module's sampler preparation operation.</summary>
[ModuleServiceContract("Texture", "Assets")]
internal interface ITextureSamplerPreparationState
{
    bool IsCompleted { get; }
    bool Succeeded { get; }
    string? Error { get; }
    void Complete();
    void Fail(string error);
}
