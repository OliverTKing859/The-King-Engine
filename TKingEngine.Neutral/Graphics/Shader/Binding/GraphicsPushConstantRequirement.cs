using TKingEngine.Internal.Shader.Stage;

namespace TKingEngine.Neutral.Graphics.Shader.Binding;

/// <summary>Push-constant requirement kept separate from descriptor-style bindings.</summary>
public sealed record GraphicsPushConstantRequirement(
    int                       Offset,
    int                       Size,
    IReadOnlySet<ShaderStage> Visibility
    )
{
    public bool IsValid => Offset >= 0 && Size > 0 && Visibility.Count > 0;

    /// <summary>
    ///     Returns <see langword="true"/> when this range's byte span intersects the other
    ///     range's byte span. Ranges that merely touch at one edge do not overlap.
    /// </summary>
    /// <param name="other">The other push-constant range to compare against.</param>
    /// <returns><see langword="true"/> if the two ranges overlap.</returns>
    public bool OverlapsWith(GraphicsPushConstantRequirement other)
    {
        int leftEnd  = checked(Offset + Size);
        int rightEnd = checked(other.Offset + other.Size);

        return Offset < rightEnd && other.Offset < leftEnd;
    }
}
