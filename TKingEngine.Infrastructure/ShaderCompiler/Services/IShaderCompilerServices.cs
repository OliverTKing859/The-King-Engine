using TKingEngine.Internal.Composition;
using TKingEngine.Internal.Shader.Compiler;
using TKingEngine.Internal.Shader.Reflection;

namespace TKingEngine.Infrastructure.ShaderCompiler.Services;

/// <summary>Creates the compiler and reflector services supplied to the Shader module.</summary>
[ModuleServiceContract("Engine", "Shader")]
internal interface IShaderCompilerServices
{
    IShaderCompiler CreateCompiler();
    IShaderReflector CreateReflector();
}
