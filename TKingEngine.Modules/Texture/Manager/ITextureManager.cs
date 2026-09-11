using TKingEngine.API.Module.Texture.Format;
using TKingEngine.Graphics.Device;
using TKingEngine.Graphics.Binding;
using TKingEngine.API.Module.Texture;
using TKingEngine.Internal.Core.Lifecycle.Cycles;
using TKingEngine.Modules.Texture.Domain;
using TextureData = TKingEngine.Modules.Texture.Domain.Texture;

namespace TKingEngine.Modules.Texture.Manager
{
    internal interface ITextureManager : IInitializable, IDisposable
    {
        void AttachDeviceAccessor(Func<GraphicsDevice?> deviceAccessor);

        TextureData Create(string name, uint width, uint height, TextureFormat format, uint mipLevels, ReadOnlyMemory<byte> data);

        TextureData CreateLogical(string name, uint width, uint height, TextureFormat format, uint mipLevels, ReadOnlyMemory<byte> data);

        TextureData? Get(string name);

        void SetFilter(string name, TextureFilter filter);

        GraphicsResourceSet? CreateResourceSet(IReadOnlyDictionary<string, ITexture> textures);

        bool Remove(string name);
    }
}
