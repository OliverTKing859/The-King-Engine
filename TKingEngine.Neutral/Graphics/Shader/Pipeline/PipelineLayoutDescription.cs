using TKingEngine.Neutral.Graphics.Shader.Binding;

namespace TKingEngine.Neutral.Graphics.Shader.Pipeline;

/// <summary>Immutable backend-neutral pipeline layout description.</summary>
public sealed class PipelineLayoutDescription
{
    // ════════════════════════════════════════════════════════════════════════════════
    // PROPERTIES
    // ════════════════════════════════════════════════════════════════════════════════
    public IReadOnlyList<GraphicsResourceLayoutDescription> ResourceLayouts { get; }
    public IReadOnlyList<GraphicsPushConstantRequirement>   PushConstants   { get; }
    public string                                           Fingerprint     { get; }

    // ════════════════════════════════════════════════════════════════════════════════
    // PIPELINE LAYOUT DESCRIPTION
    // ════════════════════════════════════════════════════════════════════════════════
    public PipelineLayoutDescription(
        IEnumerable<GraphicsResourceLayoutDescription> resourceLayouts,
        IEnumerable<GraphicsPushConstantRequirement>?  pushConstants = null
        )
    {
        ArgumentNullException.ThrowIfNull(resourceLayouts);

        ResourceLayouts = resourceLayouts
            .OrderBy(static layout => layout.LogicalSet ?? layout.Bindings.Select(binding => binding.Key.LogicalSet).DefaultIfEmpty(-1).Min())
            .ThenBy(static layout => layout.Fingerprint, StringComparer.Ordinal)
            .ToArray();

        PushConstants = ResourceLayouts
            .SelectMany(static layout => layout.PushConstants)
            .Concat(pushConstants     ?? Enumerable.Empty<GraphicsPushConstantRequirement>())
            .Distinct()
            .OrderBy(static range => range.Offset)
            .ThenBy(static range  => range.Size)
            .ToArray();

        if (PushConstants.Any(static range => !range.IsValid))
            throw new ArgumentException("The pipeline layout contains an invalid push-constant range.", nameof(pushConstants)
            );

        if (HasOverlappingPushConstants(PushConstants))
            throw new ArgumentException("Pipeline push-constant ranges must not overlap.", nameof(pushConstants)
            );

        Fingerprint = CalculateFingerprint(
            ResourceLayouts,
            PushConstants
            );
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // OVERLAPPING PUSH CONSTANTS
    // ════════════════════════════════════════════════════════════════════════════════
    private static bool HasOverlappingPushConstants(IReadOnlyList<GraphicsPushConstantRequirement> ranges)
    {
        for (int left  = 0; left < ranges.Count;         left++)
            for (int right = left + 1; right < ranges.Count; right++)
            {
                if (ranges[left].OverlapsWith(ranges[right]))
                    return true;
            }

        return false;
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // CALCULATE FINGERPRINT
    // ════════════════════════════════════════════════════════════════════════════════
    private static string CalculateFingerprint(
        IReadOnlyList<GraphicsResourceLayoutDescription> layouts,
        IReadOnlyList<GraphicsPushConstantRequirement>   pushConstants
        )
        => GraphicsContractFingerprint.Compute(
            writer =>
            {
                writer.Write(layouts.Count);

                foreach (GraphicsResourceLayoutDescription layout in layouts)
                {
                    writer.Write(layout.LogicalSet ?? -1);
                    writer.Write(layout.Fingerprint);
                }

                foreach (GraphicsPushConstantRequirement range in pushConstants.OrderBy(static range => range.Offset))
                {
                    writer.Write(range.Offset);
                    writer.Write(range.Size);

                    foreach (var stage in range.Visibility.OrderBy(static stage => stage))
                        writer.Write((int)stage);
                }
            }
            );
}
