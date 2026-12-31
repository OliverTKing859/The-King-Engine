using TKingEngine.Internal.Shader.Domain;
using TKingEngine.Internal.Shader.Reflection.Results;

namespace TKingEngine.Internal.Shader.Reflection.Reflectors;

/// <summary>Registry of published shader reflection results.</summary>
public interface IShaderReflectionRegistry
{
    void Publish(ShaderReflectionResult result);
    bool TryGet(ShaderReflectionResultId id, out ShaderReflectionResult result);
    bool TryGetForArtifact(ShaderArtifactId artifact, out ShaderReflectionResult result);
    void Clear();
}