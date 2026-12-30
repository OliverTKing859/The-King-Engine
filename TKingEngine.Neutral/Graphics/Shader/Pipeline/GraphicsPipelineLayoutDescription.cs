using System.Security.Cryptography;
using System.Text;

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

        for (int left  = 0; left < PushConstants.Count;         left++)
            for (int right = left + 1; right < PushConstants.Count; right++)
            {
                int leftEnd  = checked(PushConstants[left].Offset  + PushConstants[left].Size);
                int rightEnd = checked(PushConstants[right].Offset + PushConstants[right].Size);

                if (PushConstants[left].Offset < rightEnd && PushConstants[right].Offset < leftEnd)
                    throw new ArgumentException("Pipeline push-constant ranges must not overlap.", nameof(pushConstants)
                    );
            }

        Fingerprint = CalculateFingerprint(ResourceLayouts, PushConstants);
    }


    // ════════════════════════════════════════════════════════════════════════════════
    // CALCULATE FINGERPRINT
    // ════════════════════════════════════════════════════════════════════════════════
    private static string CalculateFingerprint(
        IReadOnlyList<GraphicsResourceLayoutDescription> layouts,
        IReadOnlyList<GraphicsPushConstantRequirement>   pushConstants
        )
    {
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(
            stream,
            Encoding.UTF8,
            leaveOpen: true
            ))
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

        return $"sha256:{Convert.ToHexString(SHA256.HashData(stream.ToArray())).ToLowerInvariant()}";
    }
}
