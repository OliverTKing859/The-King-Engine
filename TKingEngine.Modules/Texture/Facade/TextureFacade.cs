using TKingEngine.API.Module.Texture;
using TKingEngine.API.Module.Texture.Format;

using TKingEngine.Modules.Texture.Manager;

using TextureData = TKingEngine.Internal.Texture.Data.Texture;

namespace TKingEngine.Modules.Texture.Facade
{
    internal sealed class TextureFacade : ITexture
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly ITextureManager _manager;
        private readonly TextureData?    _data;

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
            set => _manager.SetFilter(RequireData().Name, value);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public TextureFacade(ITextureManager manager, TextureData? data = null)
        {
            this._manager = manager ?? throw new ArgumentNullException(nameof(manager));
            this._data    = data;
        }

        public ITexture Create(
            string               name,
            uint                 width,
            uint                 height,
            TextureFormat        format,
            uint                 mipLevels,
            ReadOnlyMemory<byte> data
            )
            => new TextureFacade(_manager, _manager.Create(
                name,
                width,
                height,
                format,
                mipLevels,
                data
                )
            );

        public ITexture? Get(string name)
            => _manager.Get(name) is TextureData texture ? new TextureFacade(_manager, texture) : null;

        public bool Remove(string name)
            => _manager.Remove(name);

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPER METHODS
        // ════════════════════════════════════════════════════════════════════════════════
        private TextureData RequireData()
        {
            _manager.RequireGameThread();

            return _data ?? throw new InvalidOperationException(
                "This texture facade is a manager facade and not a texture resource."
                );
        }
    }
}
