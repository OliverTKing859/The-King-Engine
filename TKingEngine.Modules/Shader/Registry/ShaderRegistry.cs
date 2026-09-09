using TKingEngine.API.Module.Shader;
using TKingEngine.Internal.Shader.Artifacts;
using TKingEngine.Internal.Shader.Stage;
using TKingEngine.Modules.Shader.Asset;
using TKingEngine.Modules.Shader.Binary;

namespace TKingEngine.Modules.Shader.Registry
{
    /// <summary>
    ///     Stores loaded shader assets and their backend-neutral binaries.
    /// </summary>
    internal sealed class ShaderRegistry :
        IShaderRegistry,
        IShaderBinarySource
    {
        private readonly Dictionary<string, ShaderAsset> shaderAssets = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, CompiledShaderArtifact> shaderBinaries = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<ShaderStage, CompiledShaderArtifact> stageBinaries = new();

        public bool TryGetAsset(string assetPath, out IShader shader)
        {
            if (shaderAssets.TryGetValue(assetPath, out ShaderAsset shaderAsset))
            {
                shader = shaderAsset;
                return true;
            }

            shader = null!;
            return false;
        }

        public void Register(string assetPath, ShaderAsset shaderAsset, CompiledShaderArtifact shaderBinary)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(assetPath);
            ArgumentNullException.ThrowIfNull(shaderBinary);

            shaderAssets[assetPath] = shaderAsset;
            shaderBinaries[assetPath] = shaderBinary;
            stageBinaries[shaderBinary.Stage] = shaderBinary;
        }

        public CompiledShaderArtifact RequireStage(ShaderStage stage)
            => stageBinaries.TryGetValue(stage, out CompiledShaderArtifact? shaderBinary)
                ? shaderBinary
                : throw new InvalidOperationException($"No shader binary for stage '{stage}' has been loaded.");

        public void Clear()
        {
            shaderAssets.Clear();
            shaderBinaries.Clear();
            stageBinaries.Clear();
        }
    }
}
