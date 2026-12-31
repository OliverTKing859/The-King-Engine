namespace TKingEngine.Internal.Shader.Reflection.Resources;

/// <summary>Access permissions of a reflected shader resource.</summary>
[Flags]
public enum ShaderResourceAccess
{
    None = 0,
    Read = 1,
    Write = 2,
    Atomic = 4
}