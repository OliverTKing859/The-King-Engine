namespace TKingEngine.Neutral.Graphics.Shader.Binding;

/// <summary>Logical layout requirement projected from shader reflection.</summary>
public sealed record GraphicsResourceLayoutRequirement(
    int?  Size         = null,
    int?  Alignment    = null,
    int?  ArrayStride  = null,
    int?  MatrixStride = null,
    bool? RowMajor     = null
    );
