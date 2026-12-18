using TKingEngine.Infrastructure.ShaderCompiler.Reflection;
using TKingEngine.Infrastructure.ShaderCompiler.Shaderc;
using TKingEngine.Internal.Shader.Compiler;
using TKingEngine.Internal.Shader.Reflection;

namespace TKingEngine.Infrastructure.ShaderCompiler.Services;

/// <summary>Infrastructure factory for the configured shader compiler and SPIR-V reflector.</summary>
internal sealed class ShaderCompilerServices : IShaderCompilerServices
{
    /// <inheritdoc />
    public IShaderCompiler CreateCompiler() => new ShadercShaderCompiler();

    /// <inheritdoc />
    public IShaderReflector CreateReflector() => new SpirvShaderReflector();
}
