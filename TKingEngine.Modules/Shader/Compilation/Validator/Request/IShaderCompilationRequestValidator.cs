using TKingEngine.Internal.Shader.Domain;

using TKingEngine.Modules.Shader.Compilation.Validator.Result;

namespace TKingEngine.Modules.Shader.Compilation.Validator.Request
{
    internal interface IShaderCompilationRequestValidator
    {
        ShaderCompilationValidationResult Validate(IShaderCompilationRequest request);
    }
}
