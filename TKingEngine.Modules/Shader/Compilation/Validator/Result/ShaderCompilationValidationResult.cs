using TKingEngine.Internal.Shader.Compiler;

namespace TKingEngine.Modules.Shader.Compilation.Validator.Result
{
    internal sealed class ShaderCompilationValidationResult
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public IReadOnlyList<ShaderCompilationDiagnostic> Diagnostics { get; }

        public bool IsValid => Diagnostics.Count == 0;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public ShaderCompilationValidationResult(IEnumerable<ShaderCompilationDiagnostic> diagnostics)
            => Diagnostics = diagnostics.ToArray();
    }
}
