using TKingEngine.Internal.Shader.Domain;

namespace TKingEngine.Modules.Shader.Program;

/// <summary>Stores immutable copies of program definitions for later re-composition.</summary>
internal sealed class ShaderProgramDefinitionRegistry
{
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    // FIELDS
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    private readonly object _sync = new();
    private readonly Dictionary<ShaderProgramDomainId, IShaderProgramDefinition> _definitions = new();
    private readonly Dictionary<ShaderArtifactId, HashSet<ShaderProgramDomainId>> _byArtifact = new();

    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    // DEFINITION REGISTRY
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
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
                if (!_byArtifact.TryGetValue(artifact, out HashSet<ShaderProgramDomainId>? ids))
                    _byArtifact[artifact] = ids = new();
                ids.Add(copy.Id);
            }
        }
    }

    public bool TryGet(ShaderProgramDomainId id, out IShaderProgramDefinition definition)
    {
        lock (_sync) return _definitions.TryGetValue(id, out definition!);
    }

    public IReadOnlyList<IShaderProgramDefinition> FindByArtifact(ShaderArtifactId artifact)
    {
        lock (_sync)
        {
            if (!_byArtifact.TryGetValue(artifact, out HashSet<ShaderProgramDomainId>? ids))
                return Array.Empty<IShaderProgramDefinition>();
            return ids.Select(id => _definitions[id]).ToArray();
        }
    }

    public bool Remove(ShaderProgramDomainId id)
    {
        lock (_sync)
        {
            if (!_definitions.Remove(id)) return false;
            RemoveIndexes(id);
            return true;
        }
    }

    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    // HELPER METHODS
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    private void RemoveIndexes(ShaderProgramDomainId id)
    {
        foreach (HashSet<ShaderProgramDomainId> ids in _byArtifact.Values)
            ids.Remove(id);
        foreach (ShaderArtifactId key in _byArtifact.Where(static pair => pair.Value.Count == 0).Select(static pair => pair.Key).ToArray())
            _byArtifact.Remove(key);
    }

    private static IShaderProgramDefinition Clone(IShaderProgramDefinition definition)
        => definition.Kind == ShaderProgramExecutionKind.Compute
            ? new ComputeShaderProgramArtifactDefinition(definition.Id, definition.Artifacts, definition.Label)
            : new GraphicsShaderProgramArtifactDefinition(definition.Id, definition.Artifacts, definition.Label);
}
