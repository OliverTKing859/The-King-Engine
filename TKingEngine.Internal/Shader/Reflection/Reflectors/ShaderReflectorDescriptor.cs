using TKingEngine.Internal.Shader.Domain;

namespace TKingEngine.Internal.Shader.Reflection.Reflectors;

/// <summary>Capability descriptor published by a shader reflector.</summary>
public sealed record ShaderReflectorDescriptor(
    ShaderReflectorIdentity            Identity,
    IReadOnlySet<ShaderArtifactFormat> Formats,
    bool                               IsAvailable = true
    );