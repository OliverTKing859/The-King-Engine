using TKingEngine.API.Assets;
using TKingEngine.API.Module.Shader;

namespace TKingEngine.Modules.Assets.Manager
{
    internal sealed class AssetManager : IAssets
    {
        public AssetManager(IShader shader)
        {
            ArgumentNullException.ThrowIfNull(shader);
            Shader = shader;
        }

        public IShader Shader { get; }
    }
}
