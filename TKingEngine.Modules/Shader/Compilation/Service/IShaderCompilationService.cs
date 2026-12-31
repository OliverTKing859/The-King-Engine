using TKingEngine.Internal.Shader.Compiler;
using TKingEngine.Internal.Shader.Domain;

namespace TKingEngine.Modules.Shader.Compilation.Service
{
    internal interface IShaderCompilationService
    {
        ShaderCompilationResult Compile(
            IShaderCompilationRequest request,
            CancellationToken         cancellationToken = default
            );
    }
}
