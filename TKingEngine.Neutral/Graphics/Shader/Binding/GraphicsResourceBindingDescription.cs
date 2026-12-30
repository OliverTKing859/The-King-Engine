using System.Collections.Frozen;

using TKingEngine.Internal.Shader.Stage;

namespace TKingEngine.Neutral.Graphics.Shader.Binding;

// ════════════════════════════════════════════════════════════════════════════════
// RESOURCE BINDING KEY
// ════════════════════════════════════════════════════════════════════════════════
public readonly record struct GraphicsResourceBindingKey(int LogicalSet, int Binding)
{
    public bool IsValid => LogicalSet >= 0 && Binding >= 0;
}

// ════════════════════════════════════════════════════════════════════════════════
// RESOURCE KIND
// ════════════════════════════════════════════════════════════════════════════════
public enum GraphicsResourceKind
{
    UniformBuffer,
    StorageBuffer,
    SampledImage,
    StorageImage,
    Sampler,
    CombinedImageSampler,
    TexelBuffer,
    InputAttachment,
    AccelerationStructure,
    Opaque
}

// ════════════════════════════════════════════════════════════════════════════════
// RESOURCE ACCESS
// ════════════════════════════════════════════════════════════════════════════════
[Flags]
public enum GraphicsResourceAccess
{
    None = 0,
    Read = 1,
    Write = 2,
    Atomic = 4
}

// ════════════════════════════════════════════════════════════════════════════════
// RESOURCE BINDING DESCRIPTION 1
// ════════════════════════════════════════════════════════════════════════════════
/// <summary>Immutable backend-neutral GPU binding requirement.</summary>
public sealed class GraphicsResourceBindingDescription
{
    public int?                               ArrayCount   { get; }
    public bool                               RuntimeArray { get; }
    public GraphicsResourceBindingKey         Key          { get; }
    public GraphicsResourceKind               Kind         { get; }
    public IReadOnlySet<ShaderStage>          Visibility   { get; }
    public GraphicsResourceAccess             Access       { get; }
    public GraphicsResourceLayoutRequirement? Layout       { get; }

    // ════════════════════════════════════════════════════════════════════════════════
    // RESOURCE BINDING DESCRIPTION 2
    // ════════════════════════════════════════════════════════════════════════════════
    public GraphicsResourceBindingDescription(
        GraphicsResourceBindingKey         key,
        GraphicsResourceKind               kind,
        IEnumerable<ShaderStage>           visibility,
        GraphicsResourceAccess             access       = GraphicsResourceAccess.Read,
        int?                               arrayCount   = null,
        bool                               runtimeArray = false,
        GraphicsResourceLayoutRequirement? layout = null
        )
    {
        if (!key.IsValid)
            throw new ArgumentException("The resource binding key is invalid.", nameof(key)
            );

        if (!Enum.IsDefined(kind))
            throw new ArgumentOutOfRangeException(nameof(kind)
            );

        ArgumentNullException.ThrowIfNull(visibility);
        if (arrayCount is <= 0)
            throw new ArgumentOutOfRangeException(nameof(arrayCount)
            );

        if (runtimeArray && arrayCount is not null)
            throw new ArgumentException("A runtime array cannot also have a fixed array count.", nameof(runtimeArray)
            );

        Key          = key;
        Kind         = kind;
        Visibility   = visibility.ToFrozenSet();
        Access       = access;
        ArrayCount   = arrayCount;
        RuntimeArray = runtimeArray;
        Layout       = layout;
    }
}

// ════════════════════════════════════════════════════════════════════════════════
// RESOURCE LAYOUT
// ════════════════════════════════════════════════════════════════════════════════
/// <summary>Logical layout requirement projected from shader reflection.</summary>
public sealed record GraphicsResourceLayoutRequirement(
    int?  Size         = null,
    int?  Alignment    = null,
    int?  ArrayStride  = null,
    int?  MatrixStride = null,
    bool? RowMajor     = null
    );

// ════════════════════════════════════════════════════════════════════════════════
// PUSH CONSTANT REQUIREMENT
// ════════════════════════════════════════════════════════════════════════════════
/// <summary>Push-constant requirement kept separate from descriptor-style bindings.</summary>
public sealed record GraphicsPushConstantRequirement(
    int                       Offset,
    int                       Size,
    IReadOnlySet<ShaderStage> Visibility
    )
{
    public bool IsValid => Offset >= 0 && Size > 0 && Visibility.Count > 0;
}
