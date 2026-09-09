using TKingEngine.API.Module.Shader;
using TKingEngine.Internal.Shader.Artifacts;
using TKingEngine.Internal.Shader.Stage;
using TKingEngine.Modules.Shader.Asset;
using TKingEngine.Modules.Shader.Binary;

namespace TKingEngine.Modules.Shader.Registry
{
    internal interface IShaderRegistry : IShaderBinarySource
    {
        bool TryGetAsset(string assetPath, out IShader shader);
        void Register(string assetPath, ShaderAsset shaderAsset, CompiledShaderArtifact shaderBinary);
        void Clear();
    }
}
