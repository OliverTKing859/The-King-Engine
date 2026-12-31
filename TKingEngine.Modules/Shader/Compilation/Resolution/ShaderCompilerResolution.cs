using TKingEngine.Internal.Shader.Compiler;

namespace TKingEngine.Modules.Shader.Compilation.Resolution
{
    internal sealed class ShaderCompilerResolution
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public IShaderCompiler? Compiler { get; }

        public IReadOnlyList<ShaderCompilationDiagnostic> Diagnostics { get; }

        public bool Succeeded => Compiler is not null;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public ShaderCompilerResolution(
            IShaderCompiler?                         compiler,
            IEnumerable<ShaderCompilationDiagnostic> diagnostics
            )
        {
            Compiler    = compiler;
            Diagnostics = diagnostics.ToArray();
        }
    }
}
