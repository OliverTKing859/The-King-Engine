using TKingEngine.API.Resources;

namespace TKingEngine.Modules.Resources.Registry;

internal interface IFreezableResourceRegistry
{
    void Freeze();
}

/// <summary>Mutable during content registration and read-only after freeze.</summary>
internal sealed class ResourceRegistry<T> : IResourceRegistry<T>, IFreezableResourceRegistry where T : class
{
    private readonly Dictionary<ResourceId, (T Definition, ResourceProvenance Provenance)> _entries = new();
    public int Count => _entries.Count;
    public bool IsFrozen { get; private set; }
    internal IEnumerable<KeyValuePair<ResourceId, (T Definition, ResourceProvenance Provenance)>> Entries => _entries;

    public RegistrationResult Register(ResourceId id, T definition, ResourceProvenance provenance)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(provenance);
        if (IsFrozen) return RegistrationResult.Failure("registry.frozen", "The registry is frozen.");
        if (!id.IsValid) return RegistrationResult.Failure("resource.invalid_id", "A valid resource ID is required.");
        if (_entries.TryGetValue(id, out var previous))
            return RegistrationResult.Failure("registry.duplicate", $"'{id}' from '{provenance.Source}' is already registered by '{previous.Provenance.Source}'.");
        _entries.Add(id, (definition, provenance));
        return RegistrationResult.Success;
    }

    public bool TryGet(ResourceId id, out T definition)
    {
        if (_entries.TryGetValue(id, out var entry)) { definition = entry.Definition; return true; }
        definition = null!;
        return false;
    }

    public bool TryGetProvenance(ResourceId id, out ResourceProvenance provenance)
    {
        if (_entries.TryGetValue(id, out var entry)) { provenance = entry.Provenance; return true; }
        provenance = null!;
        return false;
    }

    public IReadOnlyList<ResourceDefinitionEntry<T>> GetEntries()
        => _entries
            .OrderBy(static entry => entry.Key.ToString(), StringComparer.Ordinal)
            .Select(static entry => new ResourceDefinitionEntry<T>(entry.Key, entry.Value.Definition, entry.Value.Provenance))
            .ToArray();

    public void Freeze() => IsFrozen = true;
}
