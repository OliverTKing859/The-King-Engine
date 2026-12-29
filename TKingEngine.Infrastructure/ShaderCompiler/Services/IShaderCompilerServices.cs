using TKingEngine.Internal.Composition;
using TKingEngine.Internal.Shader.Compiler;
using TKingEngine.Internal.Shader.Reflection.Reflectors;

namespace TKingEngine.Infrastructure.ShaderCompiler.Services;

/// <summary>Creates the compiler and reflector services supplied to the Shader module.</summary>
[ModuleContractPolicy("Engine", "Shader")]
public interface IShaderCompilerServices
{
    IShaderCompiler CreateCompiler();
    IShaderReflector CreateReflector();
}
