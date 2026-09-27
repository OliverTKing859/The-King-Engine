using TKingEngine.API.Module.Texture;
using TKingEngine.API.Module.Texture.Format;

using TKingEngine.Modules.Texture.Manager;

using TextureData = TKingEngine.Modules.Texture.Domain.Texture;

namespace TKingEngine.Modules.Texture.Facade
{
    internal sealed class TextureFacade : ITexture, IDisposable
    {
        private readonly ITextureManager manager;
        private readonly TextureData?    data;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public TextureFacade(ITextureManager manager, TextureData? data = null)
        {
            this.manager = manager ?? throw new ArgumentNullException(nameof(manager));
            this.data    = data;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // TEXTURE ACCESS
        // ════════════════════════════════════════════════════════════════════════════════
        public string Name => RequireData().Name;

        public uint Width  => RequireData().Width;

        public uint Height => RequireData().Height;

        public TextureFormat Format    => RequireData().Format;

        public uint          MipLevels => RequireData().MipLevels;

        public TextureFilter Filter
        {
            get => RequireData().Filter;
            set => manager.SetFilter(RequireData().Name, value);
        }

        public ITexture Create(
            string               name,
            uint                 width,
            uint                 height,
            TextureFormat        format,
            uint                 mipLevels,
            ReadOnlyMemory<byte> data
            )
            => new TextureFacade(manager, manager.Create(
                name,
                width,
                height,
                format,
                mipLevels,
                data)
            );

        public ITexture? Get(string name)
            => manager.Get(name) is TextureData texture ? new TextureFacade(manager, texture) : null;

        public bool Remove(string name)
            => manager.Remove(name);

        public void Dispose()
            => manager.Dispose();

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPER METHODS
        // ════════════════════════════════════════════════════════════════════════════════
        private TextureData RequireData()
        {
            manager.RequireGameThread();
            return data ?? throw new InvalidOperationException("This texture facade is a manager facade and not a texture resource.");
        }
    }
}
