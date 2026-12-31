namespace TKingEngine.Internal.Composition;

/// <summary>Declares the owner of a contract and the modules allowed to consume it.</summary>
[AttributeUsage(AttributeTargets.Interface, AllowMultiple = false, Inherited = false)]
public sealed class ModuleContractPolicyAttribute(string provider, params string[] consumers) : Attribute
{
    public string Provider { get; } = string.IsNullOrWhiteSpace(provider)
        ? throw new ArgumentException(
            "A provider name is required.",
            nameof(provider)
            )
        : provider;

    public IReadOnlyList<string> Consumers { get; } = consumers ?? throw new ArgumentNullException(nameof(consumers));
}

/// <summary>Marks a facade that owns one explicitly bounded game-facing resource.</summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public sealed class EngineOwnedResourceAttribute : Attribute;
