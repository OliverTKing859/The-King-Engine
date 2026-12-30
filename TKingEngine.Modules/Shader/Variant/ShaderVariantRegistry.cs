using TKingEngine.Internal.Shader.Domain;

namespace TKingEngine.Modules.Shader.Variant;

internal interface IShaderVariantRegistry
{
    void Publish(ShaderVariant variant);
    bool TryGet(ShaderVariantId id, out ShaderVariant variant);
    IReadOnlyList<ShaderVariantId> FindByConfiguration(string fingerprint);
    void Clear();
}

internal sealed class ShaderVariantRegistry : IShaderVariantRegistry
{
    // ════════════════════════════════════════════════════════════════════════════════
    // FIELDS
    // ════════════════════════════════════════════════════════════════════════════════
    private readonly Dictionary<ShaderVariantId, ShaderVariant>   _variants = new();
    private readonly Dictionary<string, HashSet<ShaderVariantId>> _byConfiguration = new(StringComparer.Ordinal);
    private readonly object                                       _lock = new();

    // ════════════════════════════════════════════════════════════════════════════════
    // VARIANT REGISTRY
    // ════════════════════════════════════════════════════════════════════════════════
    public void Publish(ShaderVariant variant)
    {
        ArgumentNullException.ThrowIfNull(variant);
        if (!variant.Target.IsValid || !variant.ConfigurationFingerprint.StartsWith("sha256:", StringComparison.Ordinal))
            throw new InvalidOperationException(
                "Only valid shader variants can be published."
                );

        lock (_lock)
        {
            if (_variants.TryGetValue(variant.Id, out ShaderVariant? existing))
            {
                if (!string.Equals(
                    existing.ConfigurationFingerprint,
                    variant.ConfigurationFingerprint,
                    StringComparison.Ordinal
                    )
                    || existing.Target != variant.Target)
                    throw new InvalidOperationException(
                        $"Variant identity '{variant.Id}' is already registered with another configuration."
                        );

                return;
            }

            _variants.Add(variant.Id, variant);
            if (!_byConfiguration.TryGetValue(variant.ConfigurationFingerprint, out HashSet<ShaderVariantId>? ids))
            {
                ids = new HashSet<ShaderVariantId>();
                _byConfiguration.Add(variant.ConfigurationFingerprint, ids);
            }
            ids.Add(variant.Id);
        }
    }

    public bool TryGet(ShaderVariantId id, out ShaderVariant variant)
    {
        lock (_lock)
            return _variants.TryGetValue(id, out variant!);
    }

    public IReadOnlyList<ShaderVariantId> FindByConfiguration(string fingerprint)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fingerprint);
        lock (_lock)
            return _byConfiguration.TryGetValue(fingerprint, out HashSet<ShaderVariantId>? ids)
                ? ids.ToArray()
                : Array.Empty<ShaderVariantId>();
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // RESOURCE LIFECYCLE
    // ════════════════════════════════════════════════════════════════════════════════
    public void Clear()
    {
        lock (_lock)
        {
            _variants.Clear();
            _byConfiguration.Clear();
        }
    }
}
