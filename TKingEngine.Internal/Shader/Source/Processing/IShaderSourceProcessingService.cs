using TKingEngine.Internal.Shader.Source.References;
using TKingEngine.Internal.Shader.Source.Results;

namespace TKingEngine.Internal.Shader.Source.Processing;

/// <summary>Processes a shader source root into a complete result.</summary>
public interface IShaderSourceProcessingService
{
    ShaderSourceProcessingResult Process(ShaderSourceReference root);
}