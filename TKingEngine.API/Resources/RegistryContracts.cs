namespace TKingEngine.API.Resources;

/// <summary>Identifies the provider and source of a registered definition.</summary>
public sealed record ResourceProvenance(string Provider, string Source);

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
    int Count { get; }
    bool IsFrozen { get; }
}

public interface IResourceRegistry<T> : IReadOnlyResourceRegistry<T> where T : class
{
    RegistrationResult Register(ResourceId id, T definition, ResourceProvenance provenance);
    void Freeze();
}
