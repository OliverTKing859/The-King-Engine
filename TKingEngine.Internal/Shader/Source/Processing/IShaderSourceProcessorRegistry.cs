namespace TKingEngine.Internal.Shader.Source.Processing;

/// <summary>Resolves the language-specific shader source processor.</summary>
public interface IShaderSourceProcessorRegistry
{
    IShaderSourceProcessor Resolve(string language);
}