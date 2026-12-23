using TKingEngine.Internal.Shader.Domain;

namespace TKingEngine.Modules.Shader.Variant;

/// <summary>Stores immutable copies of variant definitions for hot-reload recomposition.</summary>
internal sealed class ShaderProgramVariantDefinitionRegistry
{
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    // FIELDS
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    private readonly object _sync = new();
    private readonly Dictionary<ShaderProgramVariantDomainId, ShaderProgramVariantArtifactDefinition> _definitions = new();
    private readonly Dictionary<ShaderArtifactId, HashSet<ShaderProgramVariantDomainId>> _byArtifact = new();
    private readonly Dictionary<ShaderProgramDomainId, HashSet<ShaderProgramVariantDomainId>> _byProgram = new();

    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    // VARIANT DEFINITION REGISTRY
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    public void Register(ShaderProgramVariantArtifactDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        var copy = new ShaderProgramVariantArtifactDefinition(definition.Id, definition.Program, definition.Assignments, definition.Label);
        lock (_sync)
        {
            RemoveIndexes(copy.Id);
            _definitions[copy.Id] = copy;
            if (!_byProgram.TryGetValue(copy.Program, out HashSet<ShaderProgramVariantDomainId>? programs))
                _byProgram[copy.Program] = programs = new();
            programs.Add(copy.Id);
            foreach (ShaderArtifactId artifact in copy.Assignments.Select(static value => value.Artifact).Where(static value => value.IsValid))
            {
                if (!_byArtifact.TryGetValue(artifact, out HashSet<ShaderProgramVariantDomainId>? ids))
                    _byArtifact[artifact] = ids = new();
                ids.Add(copy.Id);
            }
        }
    }

    public IReadOnlyList<ShaderProgramVariantArtifactDefinition> FindByArtifact(ShaderArtifactId artifact)
    {
        lock (_sync)
            return _byArtifact.TryGetValue(artifact, out HashSet<ShaderProgramVariantDomainId>? ids)
                ? ids.Select(id => _definitions[id]).ToArray() : Array.Empty<ShaderProgramVariantArtifactDefinition>();
    }

    public IReadOnlyList<ShaderProgramVariantArtifactDefinition> FindByProgram(ShaderProgramDomainId program)
    {
        lock (_sync)
            return _byProgram.TryGetValue(program, out HashSet<ShaderProgramVariantDomainId>? ids)
                ? ids.Select(id => _definitions[id]).ToArray() : Array.Empty<ShaderProgramVariantArtifactDefinition>();
    }

    public bool Remove(ShaderProgramVariantDomainId id)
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
    private void RemoveIndexes(ShaderProgramVariantDomainId id)
    {
        foreach (HashSet<ShaderProgramVariantDomainId> ids in _byArtifact.Values) ids.Remove(id);
        foreach (HashSet<ShaderProgramVariantDomainId> ids in _byProgram.Values) ids.Remove(id);
        foreach (ShaderArtifactId key in _byArtifact.Where(static pair => pair.Value.Count == 0).Select(static pair => pair.Key).ToArray()) _byArtifact.Remove(key);
        foreach (ShaderProgramDomainId key in _byProgram.Where(static pair => pair.Value.Count == 0).Select(static pair => pair.Key).ToArray()) _byProgram.Remove(key);
    }
}
