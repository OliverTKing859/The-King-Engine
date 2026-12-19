namespace TKingEngine.Neutral.Graphics.Binding.Resource
{
    /// <summary>
    /// Stable, non-owning neutral references to resources required by one material binding.
    /// </summary>
    public sealed class GraphicsResourceSet
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public GraphicsResourceLayout Layout { get; }

        public IReadOnlyDictionary<string, GraphicsTextureResource> Textures { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public GraphicsResourceSet(IReadOnlyDictionary<string, GraphicsTextureResource> textures)
        {
            ArgumentNullException.ThrowIfNull(textures);

            Textures = new Dictionary<string, GraphicsTextureResource>(textures, StringComparer.Ordinal);

            Layout   = new GraphicsResourceLayout(Textures.Keys);
        }
    }
}
