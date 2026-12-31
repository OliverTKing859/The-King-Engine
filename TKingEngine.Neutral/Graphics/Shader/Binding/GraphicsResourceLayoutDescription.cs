namespace TKingEngine.Neutral.Graphics.Shader.Binding;

/// <summary>Immutable logical resource layout used by a backend-neutral pipeline contract.</summary>
public sealed class GraphicsResourceLayoutDescription
{
    // ════════════════════════════════════════════════════════════════════════════════
    // PROPERTIES
    // ════════════════════════════════════════════════════════════════════════════════
    /// <summary>Explicit native descriptor-set identity; null means derive it from bindings.</summary>
    public int?   LogicalSet  { get; }
    public string Fingerprint { get; }

    public IReadOnlyList<GraphicsResourceBindingDescription> Bindings { get; }
    public IReadOnlyList<GraphicsPushConstantRequirement> PushConstants { get; }

    // ════════════════════════════════════════════════════════════════════════════════
    // RESOURCE LAYOUT DESCRIPTION
    // ════════════════════════════════════════════════════════════════════════════════
    public GraphicsResourceLayoutDescription(
        IEnumerable<GraphicsResourceBindingDescription> bindings,
        IEnumerable<GraphicsPushConstantRequirement>?   pushConstants = null,
        int?                                            logicalSet = null
        )
    {
        ArgumentNullException.ThrowIfNull(bindings);

        GraphicsResourceBindingDescription[] values = bindings
            .GroupBy(static binding => binding.Key)
            .Select(MergeBindingGroup)
            .ToArray();

        Bindings = values.OrderBy(static binding => binding.Key.LogicalSet)
            .ThenBy(static binding => binding.Key.Binding)
            .ToArray();

        if (logicalSet is < 0)
            throw new ArgumentOutOfRangeException(nameof(logicalSet)
            );

        if (logicalSet is int requestedSet && Bindings.Any(binding => binding.Key.LogicalSet != requestedSet))
            throw new ArgumentException("All bindings in a resource layout must use the explicit logical set.", nameof(logicalSet)
            );

        if (Bindings.Select(static binding => binding.Key.LogicalSet).Distinct().Skip(1).Any())
            LogicalSet = null;
        else
            LogicalSet    = logicalSet ?? Bindings.Select(static binding => (int?)binding.Key.LogicalSet).FirstOrDefault();

        PushConstants = (pushConstants ?? Enumerable.Empty<GraphicsPushConstantRequirement>()).ToArray();

        if (PushConstants.Any(static range => !range.IsValid))
            throw new ArgumentException("The resource layout contains an invalid push-constant range.", nameof(pushConstants)
            );

        if (HasOverlappingPushConstants(PushConstants))
            throw new ArgumentException("Push-constant ranges must not overlap.", nameof(pushConstants)
            );

        Fingerprint = CalculateFingerprint();
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // MERGE BINDING GROUP
    // ════════════════════════════════════════════════════════════════════════════════
    private static GraphicsResourceBindingDescription MergeBindingGroup(
        IGrouping<GraphicsResourceBindingKey,
        GraphicsResourceBindingDescription> group
        )
    {
        GraphicsResourceBindingDescription   first  = group.First();
        GraphicsResourceBindingDescription[] values = group.ToArray();

        if (values.Any(value => value.Kind != first.Kind
            || value.Access                != first.Access
            || value.ArrayCount            != first.ArrayCount
            || value.RuntimeArray          != first.RuntimeArray
            || value.Layout                != first.Layout
        ))
        {
            throw new ArgumentException(
                $"Resource binding '{first.Key.LogicalSet}:{first.Key.Binding}' has incompatible requirements.",
                nameof(group)
                );
        }

        return new GraphicsResourceBindingDescription(
            first.Key,
            first.Kind,
            values.SelectMany(static value => value.Visibility).Distinct(),
            first.Access,
            first.ArrayCount,
            first.RuntimeArray,
            first.Layout
            );
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // OVERLAPPING PUSH CONSTANTS
    // ════════════════════════════════════════════════════════════════════════════════
    private static bool HasOverlappingPushConstants(IReadOnlyList<GraphicsPushConstantRequirement> ranges)
    {
        for (int left  = 0; left < ranges.Count;            left++)
            for (int right =    left + 1; right < ranges.Count; right++)
            {
                if (ranges[left].OverlapsWith(ranges[right]))
                    return true;
            }

        return false;
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // CALCULATE FINGERPRINT
    // ════════════════════════════════════════════════════════════════════════════════
    private string CalculateFingerprint()
        => GraphicsContractFingerprint.Compute(
            writer =>
            {
                writer.Write(LogicalSet ?? (Bindings.Count == 0 ? -1 : Bindings[0].Key.LogicalSet));
                writer.Write(Bindings.Count);

                foreach (GraphicsResourceBindingDescription binding in Bindings)
                {
                    writer.Write(binding.Key.LogicalSet);
                    writer.Write(binding.Key.Binding);
                    writer.Write((int)binding.Kind);
                    writer.Write((int)binding.Access);
                    writer.Write(binding.ArrayCount ?? 0);
                    writer.Write(binding.RuntimeArray);

                    foreach (var stage in binding.Visibility.OrderBy(static stage => stage))
                        writer.Write((int)stage);
                }

                writer.Write(PushConstants.Count);

                foreach (GraphicsPushConstantRequirement range in PushConstants.OrderBy(static range => range.Offset))
                {
                    writer.Write(range.Offset);
                    writer.Write(range.Size);

                    foreach (var stage in range.Visibility.OrderBy(static stage => stage))
                        writer.Write((int)stage);
                }
            }
            );
}
