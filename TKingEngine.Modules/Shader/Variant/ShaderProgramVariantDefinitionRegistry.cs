using TKingEngine.Internal.Shader.Domain;

namespace TKingEngine.Modules.Shader.Variant;

/// <summary>Stores immutable copies of variant definitions for hot-reload recomposition.</summary>
internal sealed class ShaderProgramVariantDefinitionRegistry
{
    // ════════════════════════════════════════════════════════════════════════════════
    // FIELDS
    // ════════════════════════════════════════════════════════════════════════════════
    private readonly object _sync = new();
    private readonly Dictionary<ShaderProgramVariantId, ShaderProgramVariantDefinition> _definitions = new();
    private readonly Dictionary<ShaderArtifactId, HashSet<ShaderProgramVariantId>> _byArtifact = new();
    private readonly Dictionary<ShaderProgramId, HashSet<ShaderProgramVariantId>> _byProgram = new();

    // ════════════════════════════════════════════════════════════════════════════════
    // VARIANT DEFINITION REGISTRY
    // ════════════════════════════════════════════════════════════════════════════════
    public void Register(ShaderProgramVariantDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        var copy = new ShaderProgramVariantDefinition(definition.Id, definition.Program, definition.Assignments, definition.Label);
        lock (_sync)
        {
            RemoveIndexes(copy.Id);
            _definitions[copy.Id] = copy;
            if (!_byProgram.TryGetValue(copy.Program, out HashSet<ShaderProgramVariantId>? programs))
                _byProgram[copy.Program] = programs = new();
            programs.Add(copy.Id);
            foreach (ShaderArtifactId artifact in copy.Assignments.Select(static value => value.Artifact).Where(static value => value.IsValid))
            {
                if (!_byArtifact.TryGetValue(artifact, out HashSet<ShaderProgramVariantId>? ids))
                    _byArtifact[artifact] = ids = new();
                ids.Add(copy.Id);
            }
        }
    }

    public IReadOnlyList<ShaderProgramVariantDefinition> FindByArtifact(ShaderArtifactId artifact)
    {
        lock (_sync)
            return _byArtifact.TryGetValue(artifact, out HashSet<ShaderProgramVariantId>? ids)
                ? ids.Select(id => _definitions[id]).ToArray() : Array.Empty<ShaderProgramVariantDefinition>();
    }

    public IReadOnlyList<ShaderProgramVariantDefinition> FindByProgram(ShaderProgramId program)
    {
        lock (_sync)
            return _byProgram.TryGetValue(program, out HashSet<ShaderProgramVariantId>? ids)
                ? ids.Select(id => _definitions[id]).ToArray() : Array.Empty<ShaderProgramVariantDefinition>();
    }

    public bool Remove(ShaderProgramVariantId id)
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
    private void RemoveIndexes(ShaderProgramVariantId id)
    {
        foreach (HashSet<ShaderProgramVariantId> ids in _byArtifact.Values) ids.Remove(id);
        foreach (HashSet<ShaderProgramVariantId> ids in _byProgram.Values) ids.Remove(id);
        foreach (ShaderArtifactId key in _byArtifact.Where(static pair => pair.Value.Count == 0).Select(static pair => pair.Key).ToArray()) _byArtifact.Remove(key);
        foreach (ShaderProgramId key in _byProgram.Where(static pair => pair.Value.Count == 0).Select(static pair => pair.Key).ToArray()) _byProgram.Remove(key);
    }
}
