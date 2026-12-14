namespace TKingEngine.API.Resources;

/// <summary>Identifies the provider and source of a registered definition.</summary>
public sealed record ResourceProvenance(string Provider, string Source);

/// <summary>A registered resource definition together with the provenance that won registration.</summary>
/// <param name="Id">The canonical resource identifier.</param>
/// <param name="Definition">The immutable resource definition.</param>
/// <param name="Provenance">The provider and source that registered the definition.</param>
public sealed record ResourceDefinitionEntry<T>(ResourceId Id, T Definition, ResourceProvenance Provenance) where T : class;

public sealed record RegistryDiagnostic(string Code, string Message);

public sealed record RegistrationResult(bool Succeeded, RegistryDiagnostic? Diagnostic)
{
    public static RegistrationResult Success { get; } = new(true, null);
    public static RegistrationResult Failure(string code, string message) => new(false, new(code, message));
}

public interface IReadOnlyResourceRegistry<T> where T : class
{
    bool TryGet(ResourceId id, out T definition);
    bool TryGetProvenance(ResourceId id, out ResourceProvenance provenance);
    /// <summary>Returns a deterministic snapshot of registered definitions and their provenance.</summary>
    IReadOnlyList<ResourceDefinitionEntry<T>> GetEntries() => Array.Empty<ResourceDefinitionEntry<T>>();
    int Count { get; }
    bool IsFrozen { get; }
}

public interface IResourceRegistry<T> : IReadOnlyResourceRegistry<T> where T : class
{
    RegistrationResult Register(ResourceId id, T definition, ResourceProvenance provenance);
    void Freeze();
}
