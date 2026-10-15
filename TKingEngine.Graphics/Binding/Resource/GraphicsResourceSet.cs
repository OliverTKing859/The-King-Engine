using TKingEngine.Graphics.Device;
using TKingEngine.Graphics.Resources;

namespace TKingEngine.Graphics.Binding.Resource
{
    /// <summary>
    /// Stable, non-owning neutral references to resources required by one material binding.
    /// </summary>
    internal sealed class GraphicsResourceSet : IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public GraphicsDevice         Device { get; }

        public GraphicsResourceLayout Layout { get; }

        public IReadOnlyDictionary<string, GraphicsTextureResource> Textures { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public GraphicsResourceSet(
            GraphicsDevice                                       device,
            IReadOnlyDictionary<string, GraphicsTextureResource> textures
            )
        {
            Device = device ?? throw new ArgumentNullException(nameof(device));

            ArgumentNullException.ThrowIfNull(textures);

            Textures = new Dictionary<string, GraphicsTextureResource>(textures, StringComparer.Ordinal);

            Layout   = new GraphicsResourceLayout(Textures.Keys);
        }
        
        // ════════════════════════════════════════════════════════════════════════════════
        // RESOURCE SET LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        public void Dispose()
        {
            // ═══ The TextureManager owns the referenced image, view, and sampler resources.
        }
    }

    internal sealed record class GraphicsTextureResource(
        GraphicsImage     Image,
        GraphicsImageView ImageView,
        GraphicsSampler   Sampler
    );
}
