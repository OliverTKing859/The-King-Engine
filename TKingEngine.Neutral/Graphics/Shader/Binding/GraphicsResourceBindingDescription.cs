using System.Collections.Frozen;

using TKingEngine.Internal.Shader.Stage;

namespace TKingEngine.Neutral.Graphics.Shader.Binding;

/// <summary>Immutable backend-neutral GPU binding requirement.</summary>
public sealed class GraphicsResourceBindingDescription
{
    // ════════════════════════════════════════════════════════════════════════════════
    // PROPERTIES
    // ════════════════════════════════════════════════════════════════════════════════
    public int?                               ArrayCount   { get; }
    public bool                               RuntimeArray { get; }
    public GraphicsResourceBindingKey         Key          { get; }
    public GraphicsResourceKind               Kind         { get; }
    public IReadOnlySet<ShaderStage>          Visibility   { get; }
    public GraphicsResourceAccess             Access       { get; }
    public GraphicsResourceLayoutRequirement? Layout       { get; }

    // ════════════════════════════════════════════════════════════════════════════════
    // RESOURCE BINDING DESCRIPTION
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
