using TKingEngine.API.Resources;
using TKingEngine.API.Module.Texture;
using TKingEngine.API.Module.Texture.Format;

namespace TKingEngine.API.Module.Assets
{
    /// <summary>
    ///     Public asset facade for the game.
    /// </summary>
    public interface IAssets
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // ASSET ACCESS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     Loads an asset relative to the asset directory.
        /// </summary>
        T Load<T>(string path) where T : class;

        /// <summary>Reads a text asset through the configured asset mounts.</summary>
        string LoadText(string path) => throw new NotSupportedException("Text asset loading is not supported.");

        /// <summary>Lists files below a mounted logical directory in deterministic mount-priority order.</summary>
        IReadOnlyList<MountedAssetFile> EnumerateFiles(string mountedDirectory, string searchPattern = "*")
            => throw new NotSupportedException("Mounted asset enumeration is not supported.");

        /// <summary>Loads and decodes an image through the configured image backend.</summary>
        TextureImageData LoadTextureImage(string path)
            => throw new NotSupportedException("Decoded texture image loading is not supported.");

        /// <summary>Creates a logical texture from CPU image data; GPU allocation remains owned by TKE.</summary>
        ITexture CreateTexture(string name, TextureImageData image)
            => throw new NotSupportedException("CPU-backed texture creation is not supported.");

        /// <summary>Returns sampler feature support and limits for the active graphics device.</summary>
        TextureSamplerCapabilities GetTextureSamplerCapabilities()
            => throw new NotSupportedException("Texture sampler capabilities are not available.");

        /// <summary>Queues sampler creation on the render thread without changing active material bindings.</summary>
        ITextureSamplerPreparation PrepareTextureSamplers(IReadOnlyCollection<TextureSamplerSettings> profiles)
            => throw new NotSupportedException("Texture sampler preparation is not supported.");

        /// <summary>Creates an independent, initially empty content registration session.</summary>
        IContentRegistry CreateContentRegistry() => throw new NotSupportedException("Content registration is not supported.");

        /// <summary>Sets a game-provided fallback, or restores the engine default when null.</summary>
        void SetFallbackTexture(ITexture? texture) => throw new NotSupportedException("Texture fallback is not supported.");

        /// <summary>Resolves a texture and reports whether the fallback was used.</summary>
        TextureResolution ResolveTexture(string path) => throw new NotSupportedException("Texture resolution is not supported.");

        /// <summary>Returns the configured fallback, or the engine's generated checkerboard.</summary>
        ITexture GetFallbackTexture() => throw new NotSupportedException("Texture fallback is not supported.");
    }

    /// <summary>A texture resolution outcome, including the original request and any failure.</summary>
    public sealed record TextureResolution(ITexture Texture, string RequestedPath, bool IsFallback, string? Diagnostic);
}
