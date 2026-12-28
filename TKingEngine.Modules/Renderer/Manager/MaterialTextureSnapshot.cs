using TKingEngine.API.Module.Texture;

using TKingEngine.Internal.Texture.Data;

namespace TKingEngine.Modules.Renderer.Manager
{
    /// <summary>
    ///     Snapshot of material textures used to detect render-data changes across frames.
    /// </summary>
    internal sealed class MaterialTextureSnapshot
    {
        private readonly IReadOnlyDictionary<string, ITexture> _sourceTextures;
        public IReadOnlyDictionary<string, TextureRenderData> RenderTextures { get; }

        public MaterialTextureSnapshot(
            IReadOnlyDictionary<string, ITexture>          sourceTextures,
            IReadOnlyDictionary<string, TextureRenderData> renderTextures
            )
        {
            _sourceTextures = sourceTextures;
            RenderTextures  = renderTextures;
        }

        public bool Matches(
            IReadOnlyDictionary<string, ITexture>               currentTextures,
            IReadOnlyDictionary<string, TextureSamplerSettings> currentSampling
            )
        {
            if (!ReferenceEquals(_sourceTextures, currentTextures)
                || _sourceTextures.Count != currentTextures.Count)
                return false;

            foreach ((string slot, ITexture texture) in currentTextures)
            {
                TextureSamplerSettings expectedSettings = currentSampling.TryGetValue(slot, out TextureSamplerSettings? configured)
                    ? configured
                    : TextureSamplerSettings.FromLegacyFilter(texture.Filter);
                if (!_sourceTextures.TryGetValue(slot, out ITexture? previous)
                    || !ReferenceEquals(previous, texture)
                    || RenderTextures[slot].Settings != expectedSettings)
                    return false;
            }

            if (currentSampling.Keys.Any(slot => !currentTextures.ContainsKey(slot)))
                return false;

            return true;
        }
    }
}