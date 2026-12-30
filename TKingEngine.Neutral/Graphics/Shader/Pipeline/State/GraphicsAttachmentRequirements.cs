namespace TKingEngine.Neutral.Graphics.Shader.Pipeline.State;

/// <summary>Backend-neutral attachment format requirements of a pipeline.</summary>
public sealed record GraphicsAttachmentRequirements(
    IReadOnlyList<string> ColorFormats,
    string?               DepthFormat   = null,
    string?               StencilFormat = null,
    int                   SampleCount   = 1
    )
{
    public bool IsValid => ColorFormats is not null && SampleCount > 0;
}
