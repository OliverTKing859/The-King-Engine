namespace TKingEngine.Neutral.Graphics.Shader.Pipeline;

public enum GraphicsPrimitiveTopology
{
    PointList,
    LineList,
    LineStrip,
    TriangleList,
    TriangleStrip,
    TriangleFan,
    PatchList
}

public enum GraphicsCullMode
{
    None,
    Front,
    Back,
    FrontAndBack
}

public enum GraphicsFrontFace
{
    CounterClockwise,
    Clockwise
}

public enum GraphicsPolygonMode
{
    Fill,
    Line,
    Point
}

public enum GraphicsCompareOperation
{
    Never,
    Less,
    Equal,
    LessOrEqual,
    Greater,
    NotEqual,
    GreaterOrEqual,
    Always
}

public enum GraphicsBlendFactor
{
    Zero,
    One,
    SourceColor,
    OneMinusSourceColor,
    DestinationColor,
    OneMinusDestinationColor,
    SourceAlpha,
    OneMinusSourceAlpha,
    DestinationAlpha,
    OneMinusDestinationAlpha
}

public enum GraphicsBlendOperation
{
    Add,
    Subtract,
    ReverseSubtract,
    Minimum,
    Maximum
}

[Flags]
public enum GraphicsColorWriteMask
{
    None = 0,
    Red = 1,
    Green = 2,
    Blue = 4,
    Alpha = 8,
    All = Red | Green | Blue | Alpha
}

public sealed record GraphicsRasterizationState(
    GraphicsCullMode CullMode = GraphicsCullMode.Back,
    GraphicsFrontFace FrontFace = GraphicsFrontFace.CounterClockwise,
    GraphicsPolygonMode PolygonMode = GraphicsPolygonMode.Fill);

public sealed record GraphicsDepthStencilState(
    bool DepthTestEnabled = false,
    bool DepthWriteEnabled = false,
    GraphicsCompareOperation DepthCompare = GraphicsCompareOperation.Less,
    bool StencilTestEnabled = false);

public sealed record GraphicsMultisampleState(
    int SampleCount = 1,
    bool AlphaToCoverageEnabled = false)
{
    public bool IsValid => SampleCount > 0;
}

public sealed record GraphicsBlendAttachmentState(
    bool Enabled = false,
    GraphicsBlendFactor SourceColor = GraphicsBlendFactor.One,
    GraphicsBlendFactor DestinationColor = GraphicsBlendFactor.Zero,
    GraphicsBlendOperation ColorOperation = GraphicsBlendOperation.Add,
    GraphicsBlendFactor SourceAlpha = GraphicsBlendFactor.One,
    GraphicsBlendFactor DestinationAlpha = GraphicsBlendFactor.Zero,
    GraphicsBlendOperation AlphaOperation = GraphicsBlendOperation.Add,
    GraphicsColorWriteMask WriteMask = GraphicsColorWriteMask.All);

public sealed class GraphicsBlendState
{
    public GraphicsBlendState(IEnumerable<GraphicsBlendAttachmentState> attachments)
    {
        ArgumentNullException.ThrowIfNull(attachments);
        Attachments = attachments.ToArray();
    }

    public IReadOnlyList<GraphicsBlendAttachmentState> Attachments { get; }
}

public sealed record GraphicsAttachmentRequirements(
    IReadOnlyList<string> ColorFormats,
    string? DepthFormat = null,
    string? StencilFormat = null,
    int SampleCount = 1)
{
    public bool IsValid => ColorFormats is not null && SampleCount > 0;
}
