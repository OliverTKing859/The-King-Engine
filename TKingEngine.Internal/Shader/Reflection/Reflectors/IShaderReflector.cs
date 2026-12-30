using TKingEngine.Internal.Shader.Domain;
using TKingEngine.Internal.Shader.Reflection.Results;

namespace TKingEngine.Internal.Shader.Reflection.Reflectors;

/// <summary>Reflects a compiled shader artifact into reflection contracts.</summary>
public interface IShaderReflector
{
    ShaderReflectorDescriptor Descriptor { get; }

    ShaderReflectionResult Reflect(
        IShaderArtifact   artifact,
        CancellationToken cancellationToken = default
        );
}