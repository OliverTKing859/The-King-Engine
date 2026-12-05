using System.Security.Cryptography;
using System.Text;
using TKingEngine.Graphics.Shader.Binding;

namespace TKingEngine.Graphics.Shader.Pipeline;

/// <summary>Immutable backend-neutral pipeline layout description.</summary>
internal sealed class PipelineLayoutDescription
{
    public PipelineLayoutDescription(
        IEnumerable<GraphicsResourceLayoutDescription> resourceLayouts,
        IEnumerable<GraphicsPushConstantRequirement>? pushConstants = null)
    {
        ArgumentNullException.ThrowIfNull(resourceLayouts);
        ResourceLayouts = resourceLayouts.ToArray();
        PushConstants = (pushConstants ?? Enumerable.Empty<GraphicsPushConstantRequirement>()).ToArray();
        Fingerprint = CalculateFingerprint(ResourceLayouts, PushConstants);
    }

    public IReadOnlyList<GraphicsResourceLayoutDescription> ResourceLayouts { get; }
    public IReadOnlyList<GraphicsPushConstantRequirement> PushConstants { get; }
    public string Fingerprint { get; }

    private static string CalculateFingerprint(
        IReadOnlyList<GraphicsResourceLayoutDescription> layouts,
        IReadOnlyList<GraphicsPushConstantRequirement> pushConstants)
    {
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true))
        {
            foreach (GraphicsResourceLayoutDescription layout in layouts)
                writer.Write(layout.Fingerprint);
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
