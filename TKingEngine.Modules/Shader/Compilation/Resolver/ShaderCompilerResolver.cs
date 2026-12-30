using TKingEngine.Internal.Shader.Compiler;
using TKingEngine.Internal.Shader.Domain;

using TKingEngine.Modules.Shader.Compilation.Registry;
using TKingEngine.Modules.Shader.Compilation.Resolution;

namespace TKingEngine.Modules.Shader.Compilation.Resolver;

internal sealed class ShaderCompilerResolver : IShaderCompilerResolver
{
    // ════════════════════════════════════════════════════════════════════════════════
    // FIELDS
    // ════════════════════════════════════════════════════════════════════════════════
    private readonly IShaderCompilerRegistry _registry;

    // ════════════════════════════════════════════════════════════════════════════════
    // CONSTRUCTOR
    // ════════════════════════════════════════════════════════════════════════════════
    public ShaderCompilerResolver(IShaderCompilerRegistry registry)
        => _registry = registry ?? throw new ArgumentNullException(nameof(registry));

    // ════════════════════════════════════════════════════════════════════════════════
    // RESOLUTION
    // ════════════════════════════════════════════════════════════════════════════════
    public ShaderCompilerResolution Resolve(IShaderCompilationRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var diagnostics = new List<ShaderCompilationDiagnostic>();

        foreach (IShaderCompiler compiler in _registry.Compilers)
        {
            ShaderCompilerDescriptor descriptor = compiler.Descriptor;
            string                   compilerId = descriptor.Identity.Id.Value;

            if (!descriptor.IsAvailable)
            {
                diagnostics.Add(
                    new ShaderCompilationDiagnostic(
                        ShaderCompilationDiagnosticSeverity.Info,
                        descriptor.AvailabilityMessage
                            ?? $"Compiler '{compilerId}' is not available.",
                        Code: "CompilerUnavailable",
                        Context: compilerId,
                        Origin: ShaderDiagnosticOrigin.Capability
                        )
                    );

                continue;
            }

            ShaderCapabilityAssessment assessment = compiler.Capabilities.Assess(request);
            if (assessment.IsSupported)
                return new ShaderCompilerResolution(compiler, diagnostics);

            diagnostics.AddRange(
                assessment.Issues.Select(
                    issue => new ShaderCompilationDiagnostic(
                        ShaderCompilationDiagnosticSeverity.Info,
                    issue.Message,
                    Code: issue.Kind.ToString(),
                    Context: $"{compilerId}:{issue.Capability}",
                    Origin: ShaderDiagnosticOrigin.Capability
                        )
                    )
                );
        }

        if (_registry.Compilers.Count == 0)
        {
            diagnostics.Add(
                new ShaderCompilationDiagnostic(
                    ShaderCompilationDiagnosticSeverity.Error,
                    "No shader compiler is registered.",
                    Code: "NoCompilerRegistered",
                    Origin: ShaderDiagnosticOrigin.Capability
                    )
                );
        }

        else if (!diagnostics.Any(static diagnostic => diagnostic.Severity == ShaderCompilationDiagnosticSeverity.Error))
        {
            diagnostics.Add(
                new ShaderCompilationDiagnostic(
                    ShaderCompilationDiagnosticSeverity.Error,
                    "No registered shader compiler supports the compilation request.",
                    Code: "UnsupportedRequest",
                    Origin: ShaderDiagnosticOrigin.Capability
                    )
                );
        }

        return new ShaderCompilerResolution(null, diagnostics);
    }
}
