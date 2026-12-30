namespace TKingEngine.Neutral.Graphics.Shader.Pipeline;

// ════════════════════════════════════════════════════════════════════════════════
// PRIMITIVE TOPOLOGY
// ════════════════════════════════════════════════════════════════════════════════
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

// ════════════════════════════════════════════════════════════════════════════════
// CULLMODE
// ════════════════════════════════════════════════════════════════════════════════
public enum GraphicsCullMode
{
    None,
    Front,
    Back,
    FrontAndBack
}

// ════════════════════════════════════════════════════════════════════════════════
// FRONTFACE
// ════════════════════════════════════════════════════════════════════════════════
public enum GraphicsFrontFace
{
    CounterClockwise,
    Clockwise
}

// ════════════════════════════════════════════════════════════════════════════════
// POLYGON MODE
// ════════════════════════════════════════════════════════════════════════════════
public enum GraphicsPolygonMode
{
    Fill,
    Line,
    Point
}

// ════════════════════════════════════════════════════════════════════════════════
// COMPARE OPERATION
// ════════════════════════════════════════════════════════════════════════════════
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

// ════════════════════════════════════════════════════════════════════════════════
// BLEND FACTOR
// ════════════════════════════════════════════════════════════════════════════════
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

// ════════════════════════════════════════════════════════════════════════════════
// BLEND OPERATION
// ════════════════════════════════════════════════════════════════════════════════
public enum GraphicsBlendOperation
{
    Add,
    Subtract,
    ReverseSubtract,
    Minimum,
    Maximum
}

// ════════════════════════════════════════════════════════════════════════════════
// COLOR WRITE MASK
// ════════════════════════════════════════════════════════════════════════════════
[Flags]
public enum GraphicsColorWriteMask
{
    None  = 0,
    Red   = 1,
    Green = 2,
    Blue  = 4,
    Alpha = 8,
    All   = Red | Green | Blue | Alpha
}

// ════════════════════════════════════════════════════════════════════════════════
// RASTERIZATION STATE
// ════════════════════════════════════════════════════════════════════════════════
public sealed record GraphicsRasterizationState(
    GraphicsCullMode    CullMode    = GraphicsCullMode.Back,
    GraphicsFrontFace   FrontFace   = GraphicsFrontFace.CounterClockwise,
    GraphicsPolygonMode PolygonMode = GraphicsPolygonMode.Fill
    );

// ════════════════════════════════════════════════════════════════════════════════
// DEPTH STENCIL STATE
// ════════════════════════════════════════════════════════════════════════════════
public sealed record GraphicsDepthStencilState(
    bool                     DepthTestEnabled                 = false,
    bool                     DepthWriteEnabled                = false,
    GraphicsCompareOperation DepthCompare = GraphicsCompareOperation.Less,
    bool                     StencilTestEnabled               = false
    );

// ════════════════════════════════════════════════════════════════════════════════
// MULTISAMPLESTATE
// ════════════════════════════════════════════════════════════════════════════════
public sealed record GraphicsMultisampleState(
    int  SampleCount            = 1,
    bool AlphaToCoverageEnabled = false
    )
{
    public bool IsValid => SampleCount > 0;
}

// ════════════════════════════════════════════════════════════════════════════════
// BLEND ATTACHMENT STATE
// ════════════════════════════════════════════════════════════════════════════════
public sealed record GraphicsBlendAttachmentState(
    bool                   Enabled          = false,
    GraphicsBlendFactor    SourceColor      = GraphicsBlendFactor.One,
    GraphicsBlendFactor    DestinationColor = GraphicsBlendFactor.Zero,
    GraphicsBlendOperation ColorOperation   = GraphicsBlendOperation.Add,
    GraphicsBlendFactor    SourceAlpha      = GraphicsBlendFactor.One,
    GraphicsBlendFactor    DestinationAlpha = GraphicsBlendFactor.Zero,
    GraphicsBlendOperation AlphaOperation   = GraphicsBlendOperation.Add,
    GraphicsColorWriteMask WriteMask        = GraphicsColorWriteMask.All
    );

// ════════════════════════════════════════════════════════════════════════════════
// BLEND STATE
// ════════════════════════════════════════════════════════════════════════════════
public sealed class GraphicsBlendState
{

    public IReadOnlyList<GraphicsBlendAttachmentState> Attachments { get; }
    public GraphicsBlendState(IEnumerable<GraphicsBlendAttachmentState> attachments)
    {
        ArgumentNullException.ThrowIfNull(attachments);

        Attachments = attachments.ToArray();
    }
}

// ════════════════════════════════════════════════════════════════════════════════
// ATTACHMENT REQUIREMENTS
// ════════════════════════════════════════════════════════════════════════════════
public sealed record GraphicsAttachmentRequirements(
    IReadOnlyList<string> ColorFormats,
    string?               DepthFormat   = null,
    string?               StencilFormat = null,
    int                   SampleCount   = 1
    )
{
    public bool IsValid => ColorFormats is not null && SampleCount > 0;
}
