using TKingEngine.API.Module.Shader;

using TKingEngine.Internal.Shader.Artifacts;
using TKingEngine.Internal.Shader.Binary;
using TKingEngine.Internal.Shader.Domain;
using TKingEngine.Internal.Shader.Stage;

using TKingEngine.Modules.Shader.Asset;
using TKingEngine.Modules.Shader.Facade;
using TKingEngine.Modules.Shader.Manager;

namespace TKingEngine.Modules.Shader.Registry
{
    /// <summary>
    ///     Stores loaded shader assets and their backend-neutral binaries.
    /// </summary>
    internal sealed class ShaderRegistry :
        IShaderRegistry,
        IShaderBinarySource
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly Dictionary<string, ShaderData>                             _shaderAssets   = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, CompiledShaderArtifact>                 _shaderBinaries = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<ShaderStage, CompiledShaderArtifact>            _stageBinaries = new();
        private readonly Dictionary<ShaderArtifactId, ShaderArtifact>               _artifacts = new();
        private readonly Dictionary<ShaderArtifactId, CompiledShaderArtifact>       _compiledArtifacts = new();
        private readonly Dictionary<ShaderSourceAssetId, HashSet<ShaderArtifactId>> _artifactsBySource = new();
        private readonly Dictionary<ShaderSourceUnitId, HashSet<ShaderArtifactId>>  _artifactsByUnit = new();
        private readonly Dictionary<ShaderStage, HashSet<ShaderArtifactId>>         _artifactsByStage = new();
        private readonly IShaderManager                                             _manager;
        // ═══ Protects all three dictionaries for concurrent access during hot reload.
        private readonly object _registryLock = new();

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public ShaderRegistry(IShaderManager manager)
        {
            this._manager = manager ?? throw new ArgumentNullException(nameof(manager));
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // REGISTRATION
        // ════════════════════════════════════════════════════════════════════════════════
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

        public void Register(
            string                 assetPath,
            ShaderData             shaderAsset,
            CompiledShaderArtifact shaderBinary
            )
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(assetPath);
            ArgumentNullException.ThrowIfNull(shaderBinary);

            lock (_registryLock)
            {
                _shaderAssets[assetPath] = shaderAsset;
                _manager.Register(assetPath, shaderAsset);
                _shaderBinaries[assetPath] = shaderBinary;
                _stageBinaries[shaderBinary.Stage] = shaderBinary;
                _compiledArtifacts[shaderBinary.Id] = shaderBinary;
            }
        }

        public void Publish(ShaderArtifact artifact)
        {
            ArgumentNullException.ThrowIfNull(artifact);
            lock (_registryLock)
            {
                if (_artifacts.TryGetValue(artifact.Id, out ShaderArtifact? existing))
                {
                    if (!existing.Data.Span.SequenceEqual(artifact.Data.Span))
                        throw new InvalidOperationException(
                            $"Artifact identity '{artifact.Id}' is already registered with different data."
                            );

                    AddSecondaryIndexes(artifact);

                    return;
                }

                _artifacts.Add(artifact.Id, artifact);
                AddSecondaryIndexes(artifact);
            }
        }

        public void PublishCompiled(CompiledShaderArtifact artifact)
        {
            ArgumentNullException.ThrowIfNull(artifact);
            Publish(new ShaderArtifact(
                artifact.Id,
                artifact.Request,
                artifact.Stage,
                artifact.EntryPoint,
                artifact.Format,
                artifact.Data,
                artifact.Metadata
                )
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // ARTIFACT QUERIES
        // ════════════════════════════════════════════════════════════════════════════════
        public bool TryGet(ShaderArtifactId id, out ShaderArtifact artifact)
        {
            lock (_registryLock)
                return _artifacts.TryGetValue(id, out artifact!);
        }

        public IReadOnlyList<ShaderArtifactId> FindBySource(ShaderSourceAssetId sourceAsset)
        {
            lock (_registryLock)
                return _artifactsBySource.TryGetValue(sourceAsset, out HashSet<ShaderArtifactId>? ids)
                    ? ids.ToArray()
                    : Array.Empty<ShaderArtifactId>();
        }

        public IReadOnlyList<ShaderArtifactId> FindByStage(ShaderStage stage)
        {
            lock (_registryLock)
                return _artifactsByStage.TryGetValue(stage, out HashSet<ShaderArtifactId>? ids)
                    ? ids.ToArray()
                    : Array.Empty<ShaderArtifactId>();
        }

        public IReadOnlyList<ShaderArtifactId> FindBySourceAndStage(
            ShaderSourceAssetId sourceAsset,
            ShaderStage         stage
            )
        {
            lock (_registryLock)
            {
                if (!_artifactsBySource.TryGetValue(sourceAsset, out HashSet<ShaderArtifactId>? ids))
                    return Array.Empty<ShaderArtifactId>();

                return ids.Where(id => _artifacts[id].Stage == stage).ToArray();
            }
        }

        public IReadOnlyList<ShaderArtifactId> FindBySourceUnitAndStage(
            ShaderSourceUnitId sourceUnit,
            ShaderStage        stage
            )
        {
            lock (_registryLock)
            {
                if (!_artifactsByUnit.TryGetValue(sourceUnit, out HashSet<ShaderArtifactId>? ids))
                    return Array.Empty<ShaderArtifactId>();

                return ids.Where(id => _artifacts[id].Stage == stage).ToArray();
            }
        }

        public IReadOnlyList<ShaderArtifactId> FindByStageAndEntryPoint(
            ShaderStage stage,
            string      entryPoint
            )
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(entryPoint);
            lock (_registryLock)
            {
                if (!_artifactsByStage.TryGetValue(stage, out HashSet<ShaderArtifactId>? ids))
                    return Array.Empty<ShaderArtifactId>();

                return ids.Where(id => string.Equals(
                    _artifacts[id].EntryPoint, entryPoint, StringComparison.Ordinal
                    )
                ).ToArray();
            }
        }

        public IReadOnlyList<ShaderArtifactId> FindByTarget(ShaderCompilationTarget target)
        {
            if (!target.IsValid)
                throw new ArgumentException(
                    "The compilation target is invalid.",
                    nameof(target)
                    );

            lock (_registryLock)
            {
                return _artifacts.Values
                    .Where(artifact => artifact.Metadata.Target is ShaderCompilationTarget artifactTarget
                        && string.Equals(
                            artifactTarget.Api,
                            target.Api,
                            StringComparison.OrdinalIgnoreCase
                            )
                        && string.Equals(
                            artifactTarget.Format,
                            target.Format,
                            StringComparison.OrdinalIgnoreCase
                            )
                        && string.Equals(
                            artifactTarget.Profile,
                            target.Profile,
                            StringComparison.OrdinalIgnoreCase
                            )
                    )
                    .Select(static artifact => artifact.Id)
                    .ToArray();
            }
        }

        public CompiledShaderArtifact RequireStage(ShaderStage stage)
        {
            lock (_registryLock)
            {
                return _stageBinaries.TryGetValue(stage, out CompiledShaderArtifact? shaderBinary)
                    ? shaderBinary
                    : throw new InvalidOperationException(
                        $"No shader binary for stage '{stage}' has been loaded."
                        );
            }
        }

        public CompiledShaderArtifact Require(string assetPath, ShaderStage stage)
        {
            lock (_registryLock)
            {
                return _shaderBinaries.TryGetValue(assetPath, out CompiledShaderArtifact? binary) && binary.Stage == stage
                    ? binary
                    : throw new InvalidOperationException(
                        $"No shader binary for path '{assetPath}' and stage '{stage}' has been loaded."
                        );
            }
        }

        public bool TryGetArtifact(ShaderArtifactId id, out CompiledShaderArtifact artifact)
        {
            lock (_registryLock)
                return _compiledArtifacts.TryGetValue(id, out artifact!);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RESOURCE LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        public void Clear()
        {
            lock (_registryLock)
            {
                _shaderAssets.Clear();
                _shaderBinaries.Clear();
                _stageBinaries.Clear();
                _compiledArtifacts.Clear();
                _artifacts.Clear();
                _artifactsBySource.Clear();
                _artifactsByUnit.Clear();
                _artifactsByStage.Clear();
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPER METHODS
        // ════════════════════════════════════════════════════════════════════════════════
        private static void AddIndex<TKey>(
            IDictionary<TKey, HashSet<ShaderArtifactId>> index,
            TKey                                         key,
            ShaderArtifactId                             artifact
            )
            where TKey : notnull
        {
            if (!index.TryGetValue(key, out HashSet<ShaderArtifactId>? ids))
            {
                ids = new HashSet<ShaderArtifactId>();
                index.Add(key, ids);
            }

            ids.Add(artifact);
        }

        private void AddSecondaryIndexes(ShaderArtifact artifact)
        {
            AddIndex(
                _artifactsByStage,
                artifact.Stage,
                artifact.Id
                );
            if (artifact.Metadata.SourceAsset is ShaderSourceAssetId sourceAsset)
                AddIndex(
                    _artifactsBySource,
                    sourceAsset,
                    artifact.Id
                    );
            if (artifact.Metadata.SourceUnit is ShaderSourceUnitId sourceUnit)
                AddIndex(
                    _artifactsByUnit,
                    sourceUnit,
                    artifact.Id
                    );
        }
    }
}
