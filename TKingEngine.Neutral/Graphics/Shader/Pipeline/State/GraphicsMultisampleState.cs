namespace TKingEngine.Neutral.Graphics.Shader.Pipeline.State;

/// <summary>Backend-neutral multisampling state of a pipeline.</summary>
public sealed record GraphicsMultisampleState(
    int  SampleCount            = 1,
    bool AlphaToCoverageEnabled = false
    )
{
    public bool IsValid => SampleCount > 0;
}
