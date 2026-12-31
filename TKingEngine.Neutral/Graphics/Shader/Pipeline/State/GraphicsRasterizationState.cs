namespace TKingEngine.Neutral.Graphics.Shader.Pipeline.State;

/// <summary>Backend-neutral rasterization state of a pipeline.</summary>
public sealed record GraphicsRasterizationState(
    GraphicsCullMode    CullMode    = GraphicsCullMode.Back,
    GraphicsFrontFace   FrontFace   = GraphicsFrontFace.CounterClockwise,
    GraphicsPolygonMode PolygonMode = GraphicsPolygonMode.Fill
    );
