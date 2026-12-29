namespace TKingEngine.Internal.Shader.Reflection.Reflectors;

/// <summary>Identity of a shader reflector implementation.</summary>
public sealed record ShaderReflectorIdentity(string Id, string Technology, string Version)
{
    public bool IsValid => !string.IsNullOrWhiteSpace(Id)
        && !string.IsNullOrWhiteSpace(Technology)
        && !string.IsNullOrWhiteSpace(Version);
}