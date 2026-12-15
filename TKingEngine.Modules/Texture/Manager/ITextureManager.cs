using TKingEngine.API.Module.Texture.Format;
using TKingEngine.Graphics.Device;
using TKingEngine.API.Module.Texture;
using TKingEngine.Internal.Core.Lifecycle.Cycles;
using TKingEngine.Internal.Core.Threading;
using TKingEngine.Graphics.Binding.Resource;
using TKingEngine.Composition.Modules.Contracts.Rendering;
using TKingEngine.Composition.Modules.Contracts;

using TextureData = TKingEngine.Composition.Modules.Contracts.Rendering.Texture;

namespace TKingEngine.Modules.Texture.Manager
{
    internal interface ITextureManager : IInitializable, IDisposable
    {
        bool RequiresRenderDisposal { get; }

        void AttachDeviceAccessor(Func<GraphicsDevice?> deviceAccessor);

        void BindThreadingContext(IEngineThreadingContext threading);

        void RequireGameThread();

        TextureData Create(string name, uint width, uint height, TextureFormat format, uint mipLevels, ReadOnlyMemory<byte> data);

        TextureData CreateLogical(string name, uint width, uint height, TextureFormat format, uint mipLevels, ReadOnlyMemory<byte> data);

        TextureData? Get(string name);

        void SetFilter(string name, TextureFilter filter);

        TextureSamplerCapabilities GetSamplerCapabilities();

        ITextureSamplerPreparationState PrepareSamplers(IReadOnlyCollection<TextureSamplerSettings> profiles);

        TextureRenderData CaptureRenderData(ITexture texture);

        GraphicsResourceSet? CreateResourceSet(IReadOnlyDictionary<string, TextureRenderData> textures);

        bool Remove(string name);
    }
}
