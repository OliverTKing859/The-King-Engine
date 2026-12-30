using TKingEngine.Internal.Shader.Domain;

namespace TKingEngine.Modules.Shader.Variant;

internal sealed class ShaderProgramVariantRegistry
{
    // ════════════════════════════════════════════════════════════════════════════════
    // FIELDS
    // ════════════════════════════════════════════════════════════════════════════════
    private readonly Dictionary<ShaderProgramVariantDomainId, ShaderProgramVariant> _variants = new();
    private readonly object                                                         _lock = new();

    // ════════════════════════════════════════════════════════════════════════════════
    // VARIANT REGISTRY
    // ════════════════════════════════════════════════════════════════════════════════
    public void Publish(ShaderProgramVariant variant)
    {
        ArgumentNullException.ThrowIfNull(variant);
        lock (_lock)
        {
            if (_variants.TryGetValue(variant.Id, out ShaderProgramVariant? existing))
            {
                if (!string.Equals(
                    existing.CompositionFingerprint,
                    variant.CompositionFingerprint,
                    StringComparison.Ordinal
                    ))
                    throw new InvalidOperationException(
                        $"Program variant identity '{variant.Id}' is already registered with another composition."
                        );

                return;
            }

            _variants.Add(variant.Id, variant);
        }
    }

    public bool TryGet(ShaderProgramVariantDomainId id, out ShaderProgramVariant variant)
    {
        lock (_lock)
            return _variants.TryGetValue(id, out variant!);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // RESOURCE LIFECYCLE
    // ════════════════════════════════════════════════════════════════════════════════
    public void Clear()
    {
        lock (_lock)
            _variants.Clear();
    }
}
