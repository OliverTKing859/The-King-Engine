using TKingEngine.API.Module.Shader;
using TKingEngine.Internal.Shader.Artifacts;
using TKingEngine.Internal.Shader.Stage;
using TKingEngine.Modules.Shader.Asset;
using TKingEngine.Modules.Shader.Binary;
using TKingEngine.Modules.Shader.Manager;
using TKingEngine.Modules.Shader.Facade;

namespace TKingEngine.Modules.Shader.Registry
{
    /// <summary>
    ///     Stores loaded shader assets and their backend-neutral binaries.
    /// </summary>
    internal sealed class ShaderRegistry :
        IShaderRegistry,
        IShaderBinarySource
    {
        private readonly Dictionary<string, ShaderData> shaderAssets = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, CompiledShaderArtifact> shaderBinaries = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<ShaderStage, CompiledShaderArtifact> stageBinaries = new();
        private readonly IShaderManager manager;

        public ShaderRegistry(IShaderManager manager)
        {
            this.manager = manager ?? throw new ArgumentNullException(nameof(manager));
        }

        public bool TryGetAsset(string assetPath, out IShader shader)
        {
            if (shaderAssets.TryGetValue(assetPath, out ShaderData shaderAsset))
            {
                shader = new ShaderFacade(shaderAsset);
                return true;
            }

            shader = null!;
            return false;
        }

        public void Register(string assetPath, ShaderData shaderAsset, CompiledShaderArtifact shaderBinary)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(assetPath);
            ArgumentNullException.ThrowIfNull(shaderBinary);

            shaderAssets[assetPath] = shaderAsset;
            manager.Register(assetPath, shaderAsset);
            shaderBinaries[assetPath] = shaderBinary;
            stageBinaries[shaderBinary.Stage] = shaderBinary;
        }

        public CompiledShaderArtifact RequireStage(ShaderStage stage)
            => stageBinaries.TryGetValue(stage, out CompiledShaderArtifact? shaderBinary)
                ? shaderBinary
                : throw new InvalidOperationException($"No shader binary for stage '{stage}' has been loaded.");

        public CompiledShaderArtifact Require(string assetPath, ShaderStage stage)
            => shaderBinaries.TryGetValue(assetPath, out CompiledShaderArtifact? binary) && binary.Stage == stage
                ? binary
                : throw new InvalidOperationException(
                    $"No shader binary for path '{assetPath}' and stage '{stage}' has been loaded.");

        public void Clear()
        {
            shaderAssets.Clear();
            shaderBinaries.Clear();
            stageBinaries.Clear();
        }
    }
}
