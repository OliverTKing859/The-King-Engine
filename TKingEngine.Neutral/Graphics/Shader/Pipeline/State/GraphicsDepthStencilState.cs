namespace TKingEngine.Neutral.Graphics.Shader.Pipeline.State;

/// <summary>Backend-neutral depth and stencil test state of a pipeline.</summary>
public sealed record GraphicsDepthStencilState(
    bool                     DepthTestEnabled                 = false,
    bool                     DepthWriteEnabled                = false,
    GraphicsCompareOperation DepthCompare = GraphicsCompareOperation.Less,
    bool                     StencilTestEnabled               = false
    );
