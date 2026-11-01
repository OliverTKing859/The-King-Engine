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
        private readonly Dictionary<string, ShaderData>            _shaderAssets   = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, CompiledShaderArtifact> _shaderBinaries = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<ShaderStage, CompiledShaderArtifact> _stageBinaries = new();
        private readonly IShaderManager _manager;
        // Protects all three dictionaries for concurrent access during hot reload.
        private readonly object _registryLock = new();

        public ShaderRegistry(IShaderManager manager)
        {
            this._manager = manager ?? throw new ArgumentNullException(nameof(manager));
        }

        public bool TryGetAsset(string assetPath, out IShader shader)
        {
            lock (_registryLock)
            {
                if (_shaderAssets.TryGetValue(assetPath, out ShaderData shaderAsset))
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

            lock (_registryLock)
            {
                _shaderAssets[assetPath] = shaderAsset;
                _manager.Register(assetPath, shaderAsset);
                _shaderBinaries[assetPath] = shaderBinary;
                _stageBinaries[shaderBinary.Stage] = shaderBinary;
            }
        }

        public CompiledShaderArtifact RequireStage(ShaderStage stage)
        {
            lock (_registryLock)
            {
                return _stageBinaries.TryGetValue(stage, out CompiledShaderArtifact? shaderBinary)
                    ? shaderBinary
                    : throw new InvalidOperationException($"No shader binary for stage '{stage}' has been loaded.");
            }
        }

        public CompiledShaderArtifact Require(string assetPath, ShaderStage stage)
        {
            lock (_registryLock)
            {
                return _shaderBinaries.TryGetValue(assetPath, out CompiledShaderArtifact? binary) && binary.Stage == stage
                    ? binary
                    : throw new InvalidOperationException(
                        $"No shader binary for path '{assetPath}' and stage '{stage}' has been loaded.");
            }
        }

        public void Clear()
        {
            lock (_registryLock)
            {
                _shaderAssets.Clear();
                _shaderBinaries.Clear();
                _stageBinaries.Clear();
            }
        }
    }
}
