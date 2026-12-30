using TKingEngine.Internal.Shader.Source.References;

namespace TKingEngine.Internal.Shader.Source.Resolution;

/// <summary>Resolves shader source references to source assets and units.</summary>
public interface IShaderSourceResolver
{
    ShaderSourceResolution Resolve(
        ShaderSourceReference          reference,
        ShaderSourceResolutionContext? context = null
        );
}