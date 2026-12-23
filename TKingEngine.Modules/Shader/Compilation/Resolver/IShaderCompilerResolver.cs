using TKingEngine.Internal.Shader.Domain;

using TKingEngine.Modules.Shader.Compilation.Resolution;

namespace TKingEngine.Modules.Shader.Compilation.Resolver
{
    internal interface IShaderCompilerResolver
    {
        ShaderCompilerResolution Resolve(IShaderCompilationRequest request);
    }

}
