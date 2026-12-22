using TKingEngine.Internal.Shader.Domain;

namespace TKingEngine.Modules.Shader.Program;

/// <summary>Stores immutable copies of program definitions for later re-composition.</summary>
internal sealed class ShaderProgramDefinitionRegistry
{
    // ════════════════════════════════════════════════════════════════════════════════
    // FIELDS
    // ════════════════════════════════════════════════════════════════════════════════
    private readonly object _sync = new();
    private readonly Dictionary<ShaderProgramId, IShaderProgramDefinition> _definitions = new();
    private readonly Dictionary<ShaderArtifactId, HashSet<ShaderProgramId>> _byArtifact = new();

    // ════════════════════════════════════════════════════════════════════════════════
    // DEFINITION REGISTRY
    // ════════════════════════════════════════════════════════════════════════════════
    public void Register(IShaderProgramDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        IShaderProgramDefinition copy = Clone(definition);
        lock (_sync)
        {
            RemoveIndexes(copy.Id);
            _definitions[copy.Id] = copy;
            foreach (ShaderArtifactId artifact in copy.Artifacts.Select(static value => value.Artifact).Where(static value => value.IsValid))
            {
                if (!_byArtifact.TryGetValue(artifact, out HashSet<ShaderProgramId>? ids))
                    _byArtifact[artifact] = ids = new();
                ids.Add(copy.Id);
            }
        }
    }

    public bool TryGet(ShaderProgramId id, out IShaderProgramDefinition definition)
    {
        lock (_sync) return _definitions.TryGetValue(id, out definition!);
    }

    public IReadOnlyList<IShaderProgramDefinition> FindByArtifact(ShaderArtifactId artifact)
    {
        lock (_sync)
        {
            if (!_byArtifact.TryGetValue(artifact, out HashSet<ShaderProgramId>? ids))
                return Array.Empty<IShaderProgramDefinition>();
            return ids.Select(id => _definitions[id]).ToArray();
        }
    }

    public bool Remove(ShaderProgramId id)
    {
        lock (_sync)
        {
            if (!_definitions.Remove(id)) return false;
            RemoveIndexes(id);
            return true;
        }
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // HELPER METHODS
    // ════════════════════════════════════════════════════════════════════════════════
    private void RemoveIndexes(ShaderProgramId id)
    {
        foreach (HashSet<ShaderProgramId> ids in _byArtifact.Values)
            ids.Remove(id);
        foreach (ShaderArtifactId key in _byArtifact.Where(static pair => pair.Value.Count == 0).Select(static pair => pair.Key).ToArray())
            _byArtifact.Remove(key);
    }

    private static IShaderProgramDefinition Clone(IShaderProgramDefinition definition)
        => definition.Kind == ShaderProgramKind.Compute
            ? new ComputeShaderProgramDefinition(definition.Id, definition.Artifacts, definition.Label)
            : new GraphicsShaderProgramDefinition(definition.Id, definition.Artifacts, definition.Label);
}
