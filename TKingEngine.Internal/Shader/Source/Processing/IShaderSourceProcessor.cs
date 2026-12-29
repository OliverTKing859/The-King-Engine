using TKingEngine.Internal.Shader.Domain;

namespace TKingEngine.Internal.Shader.Source.Processing;

/// <summary>Processes raw shader source units for a specific language.</summary>
public interface IShaderSourceProcessor
{
    string Language { get; }

    ShaderSourceProcessingFragment Process(IShaderSourceUnit sourceUnit);
}