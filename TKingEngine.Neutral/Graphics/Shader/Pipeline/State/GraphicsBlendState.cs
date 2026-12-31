namespace TKingEngine.Neutral.Graphics.Shader.Pipeline.State;

/// <summary>Backend-neutral blend state of a pipeline: one attachment entry per color target.</summary>
public sealed class GraphicsBlendState
{
    // ════════════════════════════════════════════════════════════════════════════════
    // PROPERTIES
    // ════════════════════════════════════════════════════════════════════════════════
    public IReadOnlyList<GraphicsBlendAttachmentState> Attachments { get; }

    // ════════════════════════════════════════════════════════════════════════════════
    // BLEND STATE
    // ════════════════════════════════════════════════════════════════════════════════
    public GraphicsBlendState(IEnumerable<GraphicsBlendAttachmentState> attachments)
    {
        ArgumentNullException.ThrowIfNull(attachments);

        Attachments = attachments.ToArray();
    }
}
