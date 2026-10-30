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
        private readonly Dictionary<string, ShaderData>            shaderAssets   = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, CompiledShaderArtifact> shaderBinaries = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<ShaderStage, CompiledShaderArtifact> stageBinaries = new();
        private readonly IShaderManager manager;
        // Protects all three dictionaries for concurrent access during hot reload.
        private readonly object registryLock = new();

        public ShaderRegistry(IShaderManager manager)
        {
            this.manager = manager ?? throw new ArgumentNullException(nameof(manager));
        }

        public bool TryGetAsset(string assetPath, out IShader shader)
        {
            lock (registryLock)
            {
                if (shaderAssets.TryGetValue(assetPath, out ShaderData shaderAsset))
                {
                    shader = new ShaderFacade(shaderAsset);
                    return true;
                }

                shader = null!;
                return false;
            }
        }

        public void Register(string assetPath, ShaderData shaderAsset, CompiledShaderArtifact shaderBinary)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(assetPath);
            ArgumentNullException.ThrowIfNull(shaderBinary);

            lock (registryLock)
            {
                shaderAssets[assetPath] = shaderAsset;
                manager.Register(assetPath, shaderAsset);
                shaderBinaries[assetPath] = shaderBinary;
                stageBinaries[shaderBinary.Stage] = shaderBinary;
            }
        }

        public CompiledShaderArtifact RequireStage(ShaderStage stage)
        {
            lock (registryLock)
            {
                return stageBinaries.TryGetValue(stage, out CompiledShaderArtifact? shaderBinary)
                    ? shaderBinary
                    : throw new InvalidOperationException($"No shader binary for stage '{stage}' has been loaded.");
            }
        }

        public CompiledShaderArtifact Require(string assetPath, ShaderStage stage)
        {
            lock (registryLock)
            {
                return shaderBinaries.TryGetValue(assetPath, out CompiledShaderArtifact? binary) && binary.Stage == stage
                    ? binary
                    : throw new InvalidOperationException(
                        $"No shader binary for path '{assetPath}' and stage '{stage}' has been loaded.");
            }
        }

        public void Clear()
        {
            lock (registryLock)
            {
                shaderAssets.Clear();
                shaderBinaries.Clear();
                stageBinaries.Clear();
            }
        }
    }
}
