using TKingEngine.API.Module.Texture.Format;
using TKingEngine.Graphics.Device;
using TKingEngine.API.Module.Texture;
using TKingEngine.Internal.Core.Lifecycle.Cycles;
using TKingEngine.Internal.Core.Threading;
using TKingEngine.Modules.Texture.Domain;
using TextureData = TKingEngine.Modules.Texture.Domain.Texture;
using TKingEngine.Graphics.Binding.Resource;

namespace TKingEngine.Modules.Texture.Manager
{
    internal interface ITextureManager : IInitializable, IDisposable
    {
        void AttachDeviceAccessor(Func<GraphicsDevice?> deviceAccessor);

        void BindThreadingContext(IEngineThreadingContext threading);

        void RequireGameThread();

        TextureData Create(string name, uint width, uint height, TextureFormat format, uint mipLevels, ReadOnlyMemory<byte> data);

        TextureData CreateLogical(string name, uint width, uint height, TextureFormat format, uint mipLevels, ReadOnlyMemory<byte> data);

        TextureData? Get(string name);

        void SetFilter(string name, TextureFilter filter);

        TextureRenderData CaptureRenderData(ITexture texture);

        GraphicsResourceSet? CreateResourceSet(IReadOnlyDictionary<string, TextureRenderData> textures);

        bool Remove(string name);
    }
}
