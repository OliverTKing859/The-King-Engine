namespace TKingEngine.Neutral.Graphics.Shader.Binding;

/// <summary>
///     Backend-neutral access pattern a shader expects from the bound resource.
/// </summary>
[Flags]
public enum GraphicsResourceAccess
{
    None = 0,
    Read = 1,
    Write = 2,
    Atomic = 4
}
