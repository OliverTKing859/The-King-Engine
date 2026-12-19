using TKingEngine.API.Module.Assets;
using TKingEngine.API.Module.Texture;
using TKingEngine.Neutral.Graphics.Binding.Resource;
using TKingEngine.Internal.Assets;
using TKingEngine.Internal.Composition;
using TKingEngine.Internal.Texture.Data;

namespace TKingEngine.Modules.Texture.Contracts;

[ModuleContractPolicy("Texture", "Composition")]
public interface ITextureContract
{
    ITexture Texture { get; }
}

[ModuleContractPolicy("Texture", "Renderer", "Composition")]
public interface ITextureRenderDataProvider
{
    TextureRenderData CaptureRenderData(ITexture texture);
    GraphicsResourceSet? CreateResourceSet(IReadOnlyDictionary<string, TextureRenderData> textures);
}

[ModuleContractPolicy("Texture", "Assets")]
public interface ITextureAssetContract
{
    TextureImageData LoadImage(string path, IAssetLoader loader);
    ITexture CreateTexture(string name, TextureImageData image);
    ITexture CreateFallbackTexture();
    TextureSamplerCapabilities GetSamplerCapabilities();
    ITextureSamplerPreparationState PrepareSamplers(IReadOnlyCollection<TextureSamplerSettings> profiles);
}

/// <summary>Tracks completion of a texture module's sampler preparation operation.</summary>
[ModuleContractPolicy("Texture", "Assets")]
public interface ITextureSamplerPreparationState
{
    bool IsCompleted { get; }
    bool Succeeded { get; }
    string? Error { get; }
    void Complete();
    void Fail(string error);
}
