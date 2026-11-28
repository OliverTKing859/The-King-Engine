using Silk.NET.Shaderc;

using TKingEngine.Internal.Shader.Artifacts;
using TKingEngine.Internal.Graphics.Shader;
using TKingEngine.Internal.Shader.Stage;

namespace TKingEngine.Infrastructure.Graphics.ShaderCompiler
{
    /// <summary>Shaderc implementation of the neutral shader compiler boundary.</summary>
    internal unsafe sealed class ShadercShaderCompiler : IShaderCompiler
    {
        public CompiledShaderArtifact Compile(
            string      sourcePath,
            string      source,
            ShaderStage stage
            )
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(sourcePath);
            ArgumentNullException.ThrowIfNull(source);

            Shaderc shaderc = Shaderc.GetApi();

            Compiler* compiler = shaderc.CompilerInitialize();

            if (compiler is null)
                throw new InvalidOperationException("Shaderc compiler initialization failed.");

            CompileOptions* options = shaderc.CompileOptionsInitialize();

            if (options is null)
            {
                shaderc.CompilerRelease(compiler);
                throw new InvalidOperationException("Shaderc compile options initialization failed.");
            }

            CompilationResult* result = null;

            try
            {
                shaderc.CompileOptionsSetSourceLanguage(options, SourceLanguage.Glsl);
                result = shaderc.CompileIntoSpv(
                    compiler,
                    source,
                    (nuint)source.Length,
                    ToShaderKind(stage),
                    sourcePath,
                    "main",
                    options);

                if (result is null)
                    throw new InvalidOperationException(
                        $"Shader compilation failed. Shader: {sourcePath}; Stage: {stage}; " +
                        "Compiler: Shaderc; Compiler diagnostic: no result was returned."
                );

                CompilationStatus status = shaderc.ResultGetCompilationStatus(result);

                if (status != CompilationStatus.Success)
                {
                    string diagnostic = shaderc.ResultGetErrorMessageS(result) ?? "Unknown Shaderc error.";
                    throw new InvalidOperationException(
                        $"Shader compilation failed. Shader: {sourcePath}; Stage: {stage}; " +
                        $"Compiler: Shaderc; Compiler diagnostic: {diagnostic}"
                    );
                }

                nuint length = shaderc.ResultGetLength(result);
                byte* bytes  = shaderc.ResultGetBytes(result);

                byte[] bytecode = new ReadOnlySpan<byte>(bytes, checked((int)length)).ToArray();

                return new CompiledShaderArtifact(stage, bytecode, sourcePath, "main", "SPIR-V");
            }
            finally
            {
                if (result is not null)
                    shaderc.ResultRelease(result);

                shaderc.CompileOptionsRelease(options);
                shaderc.CompilerRelease(compiler);
            }
        }

        private static ShaderKind ToShaderKind(ShaderStage stage)
            => stage switch
            {
                ShaderStage.Vertex   => ShaderKind.VertexShader,
                ShaderStage.Fragment => ShaderKind.FragmentShader,

                _ => throw new NotSupportedException(
                    $"Shaderc compilation for stage '{stage}' is not configured yet.")
            };
    }
}
