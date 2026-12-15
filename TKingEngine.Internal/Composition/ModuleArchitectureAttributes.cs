namespace TKingEngine.Internal.Composition;

/// <summary>Declares the module that owns a service contract and the modules allowed to consume it.</summary>
[AttributeUsage(AttributeTargets.Interface, AllowMultiple = false, Inherited = false)]
internal sealed class ModuleServiceContractAttribute(string provider, params string[] consumers) : Attribute
{
    public string Provider { get; } = string.IsNullOrWhiteSpace(provider)
        ? throw new ArgumentException("A provider name is required.", nameof(provider))
        : provider;

    public IReadOnlyList<string> Consumers { get; } = consumers ?? throw new ArgumentNullException(nameof(consumers));
}

/// <summary>Marks a facade that owns one explicitly bounded game-facing resource.</summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
internal sealed class EngineOwnedResourceAttribute : Attribute;
