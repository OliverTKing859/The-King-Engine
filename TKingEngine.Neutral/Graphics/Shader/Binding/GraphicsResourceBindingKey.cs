namespace TKingEngine.Neutral.Graphics.Shader.Binding;

/// <summary>
///     Backend-neutral identity of a single resource binding inside a logical descriptor set.
/// </summary>
public readonly record struct GraphicsResourceBindingKey(int LogicalSet, int Binding)
{
    public bool IsValid => LogicalSet >= 0 && Binding >= 0;
}
